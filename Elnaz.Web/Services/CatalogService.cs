using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Services;

public record ServiceResult(bool Success, string Message);

public interface ICatalogService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<Category?> GetCategoryByIdAsync(int id);
    Task<ServiceResult> CreateCategoryAsync(Category category);
    Task<ServiceResult> UpdateCategoryAsync(Category category);
    Task<ServiceResult> DeleteCategoryAsync(int id);

    Task<List<Product>> GetProductsAsync(string? search = null, int? categoryId = null, string? sortBy = null, bool includeInactive = false);
    Task<Product?> GetProductDetailsAsync(int id, bool includeHiddenReviews = false);
    Task<ServiceResult> CreateProductAsync(Product product, ImageValidationResult? image);
    Task<ServiceResult> UpdateProductAsync(Product product, ImageValidationResult? image);
    Task<ServiceResult> DeleteOrDeactivateProductAsync(int id);
}

public class CatalogService : ICatalogService
{
    private readonly ApplicationDbContext _context;

    public CatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<Category>> GetCategoriesAsync() =>
        _context.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<Category?> GetCategoryByIdAsync(int id) =>
        _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ServiceResult> CreateCategoryAsync(Category category)
    {
        var exists = await _context.Categories.AnyAsync(c => c.Name.ToLower() == category.Name.Trim().ToLower());
        if (exists)
            return new ServiceResult(false, "A category with this name already exists.");

        category.Name = category.Name.Trim();
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Category created successfully.");
    }

    public async Task<ServiceResult> UpdateCategoryAsync(Category category)
    {
        var existing = await _context.Categories.FindAsync(category.Id);
        if (existing == null)
            return new ServiceResult(false, "Category not found.");

        var duplicate = await _context.Categories.AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == category.Name.Trim().ToLower());
        if (duplicate)
            return new ServiceResult(false, "Another category with this name already exists.");

        existing.Name = category.Name.Trim();
        existing.Description = category.Description?.Trim();
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Category updated successfully.");
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
            return new ServiceResult(false, "Category not found.");

        if (category.Products.Any())
            return new ServiceResult(false, "Cannot delete a category that contains products.");

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Category deleted successfully.");
    }

    public async Task<List<Product>> GetProductsAsync(string? search = null, int? categoryId = null, string? sortBy = null, bool includeInactive = false)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .Include(p => p.Image)
            .Include(p => p.Reviews.Where(r => !r.IsHidden))
            .AsQueryable();

        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.SKU.ToLower().Contains(term));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Name)
        };

        return await query.ToListAsync();
    }

    public async Task<Product?> GetProductDetailsAsync(int id, bool includeHiddenReviews = false)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .Include(p => p.Image)
            .Include(p => p.Reviews)
                .ThenInclude(r => r.User)
                    .ThenInclude(u => u.Profile)
            .AsQueryable();

        var product = await query.FirstOrDefaultAsync(p => p.Id == id);
        if (product != null && !includeHiddenReviews)
        {
            product.Reviews = product.Reviews.Where(r => !r.IsHidden).OrderByDescending(r => r.CreatedAt).ToList();
        }
        return product;
    }

    public async Task<ServiceResult> CreateProductAsync(Product product, ImageValidationResult? image)
    {
        var skuExists = await _context.Products.AnyAsync(p => p.SKU.ToLower() == product.SKU.Trim().ToLower());
        if (skuExists)
            return new ServiceResult(false, "A watch with this SKU already exists.");

        product.SKU = product.SKU.Trim().ToUpperInvariant();
        product.Name = product.Name.Trim();

        if (image is { Success: true, Data: not null })
        {
            product.Image = new ProductImage
            {
                Data = image.Data,
                ContentType = image.ContentType ?? "image/png",
                FileName = image.FileName ?? $"{product.SKU.ToLowerInvariant()}.png"
            };
        }
        else
        {
            product.Image = new ProductImage
            {
                Data = PlaceholderImageGenerator.CreateWatchPng(Random.Shared.Next(0, 6)),
                ContentType = "image/png",
                FileName = $"{product.SKU.ToLowerInvariant()}.png"
            };
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Watch added successfully.");
    }

    public async Task<ServiceResult> UpdateProductAsync(Product product, ImageValidationResult? image)
    {
        var existing = await _context.Products
            .Include(p => p.Image)
            .FirstOrDefaultAsync(p => p.Id == product.Id);

        if (existing == null)
            return new ServiceResult(false, "Watch not found.");

        var skuConflict = await _context.Products.AnyAsync(p => p.Id != product.Id && p.SKU.ToLower() == product.SKU.Trim().ToLower());
        if (skuConflict)
            return new ServiceResult(false, "Another watch already uses this SKU.");

        existing.Name = product.Name.Trim();
        existing.SKU = product.SKU.Trim().ToUpperInvariant();
        existing.Description = product.Description.Trim();
        existing.Price = product.Price;
        existing.Stock = product.Stock;
        existing.CategoryId = product.CategoryId;
        existing.DialColour = product.DialColour.Trim();
        existing.StrapMaterial = product.StrapMaterial.Trim();
        existing.CaseSizeMm = product.CaseSizeMm;
        existing.WaterResistance = product.WaterResistance.Trim();
        existing.IsActive = product.IsActive;

        if (image is { Success: true, Data: not null })
        {
            if (existing.Image == null)
            {
                existing.Image = new ProductImage
                {
                    ProductId = existing.Id,
                    Data = image.Data,
                    ContentType = image.ContentType ?? "image/png",
                    FileName = image.FileName ?? "watch.png"
                };
            }
            else
            {
                existing.Image.Data = image.Data;
                existing.Image.ContentType = image.ContentType ?? "image/png";
                existing.Image.FileName = image.FileName ?? "watch.png";
                existing.Image.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Watch updated successfully.");
    }

    public async Task<ServiceResult> DeleteOrDeactivateProductAsync(int id)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return new ServiceResult(false, "Watch not found.");

        var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.ProductId == id);
        if (hasOrders)
        {
            product.IsActive = false;
            await _context.SaveChangesAsync();
            return new ServiceResult(true, "Watch has previous orders, so it was deactivated instead of deleted.");
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Watch deleted permanently.");
    }
}
