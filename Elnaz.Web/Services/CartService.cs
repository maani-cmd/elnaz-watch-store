using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Services;

public record CartTotals(decimal Subtotal, decimal DeliveryFee, decimal Total);

public interface ICartService
{
    Task<Cart> GetOrCreateCartAsync(string userId);
    Task<int> GetCartItemCountAsync(string userId);
    Task<ServiceResult> AddToCartAsync(string userId, int productId, int quantity = 1);
    Task<ServiceResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity);
    Task<ServiceResult> RemoveItemAsync(string userId, int cartItemId);
    Task<ServiceResult> ValidateCartStockAsync(string userId);
    CartTotals CalculateTotals(IEnumerable<CartItem> items);
}

public class CartService : ICartService
{
    public const decimal StandardDeliveryFee = 250m;
    public const decimal FreeDeliveryThreshold = 25000m;

    private readonly ApplicationDbContext _context;

    public CartService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _context.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
        }

        return cart;
    }

    public async Task<int> GetCartItemCountAsync(string userId)
    {
        return await _context.CartItems
            .Where(ci => ci.Cart.UserId == userId)
            .SumAsync(ci => (int?)ci.Quantity) ?? 0;
    }

    public async Task<ServiceResult> AddToCartAsync(string userId, int productId, int quantity = 1)
    {
        if (quantity < 1)
            return new ServiceResult(false, "Quantity must be at least 1.");

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product == null)
            return new ServiceResult(false, "This watch is not available.");

        if (product.Stock < 1)
            return new ServiceResult(false, "This watch is currently out of stock.");

        var cart = await GetOrCreateCartAsync(userId);
        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var desiredQuantity = (existingItem?.Quantity ?? 0) + quantity;

        if (desiredQuantity > product.Stock)
            return new ServiceResult(false, $"Only {product.Stock} unit(s) of {product.Name} available in stock.");

        if (existingItem != null)
        {
            existingItem.Quantity = desiredQuantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return new ServiceResult(true, $"{product.Name} added to your shopping bag.");
    }

    public async Task<ServiceResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity)
    {
        var item = await _context.CartItems
            .Include(ci => ci.Cart)
            .Include(ci => ci.Product)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == userId);

        if (item == null)
            return new ServiceResult(false, "Cart item not found.");

        if (quantity <= 0)
        {
            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return new ServiceResult(true, "Item removed from bag.");
        }

        if (!item.Product.IsActive || quantity > item.Product.Stock)
            return new ServiceResult(false, $"Only {item.Product.Stock} unit(s) of {item.Product.Name} available.");

        item.Quantity = quantity;
        item.Cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Quantity updated.");
    }

    public async Task<ServiceResult> RemoveItemAsync(string userId, int cartItemId)
    {
        var item = await _context.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == userId);

        if (item == null)
            return new ServiceResult(false, "Cart item not found.");

        _context.CartItems.Remove(item);
        item.Cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return new ServiceResult(true, "Item removed from your bag.");
    }

    public async Task<ServiceResult> ValidateCartStockAsync(string userId)
    {
        var cart = await GetOrCreateCartAsync(userId);
        if (!cart.Items.Any())
            return new ServiceResult(false, "Your shopping bag is empty.");

        foreach (var item in cart.Items)
        {
            if (!item.Product.IsActive)
                return new ServiceResult(false, $"{item.Product.Name} is no longer available.");
            if (item.Quantity > item.Product.Stock)
                return new ServiceResult(false, $"Insufficient stock for {item.Product.Name}. Available: {item.Product.Stock}.");
        }

        return new ServiceResult(true, "Stock verified.");
    }

    public CartTotals CalculateTotals(IEnumerable<CartItem> items)
    {
        var subtotal = items.Sum(i => i.Product.Price * i.Quantity);
        if (subtotal <= 0)
            return new CartTotals(0m, 0m, 0m);

        var deliveryFee = subtotal >= FreeDeliveryThreshold ? 0m : StandardDeliveryFee;
        return new CartTotals(subtotal, deliveryFee, subtotal + deliveryFee);
    }
}
