using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elnaz.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminProductsController : Controller
{
    private readonly ICatalogService _catalogService;
    private readonly IImageService _imageService;

    public AdminProductsController(ICatalogService catalogService, IImageService imageService)
    {
        _catalogService = catalogService;
        _imageService = imageService;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        ViewBag.Categories = await _catalogService.GetCategoriesAsync();
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        var products = await _catalogService.GetProductsAsync(search, categoryId, "newest", includeInactive: true);
        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new ProductFormViewModel
        {
            Categories = await _catalogService.GetCategoriesAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        model.Categories = await _catalogService.GetCategoriesAsync();
        if (!ModelState.IsValid)
            return View("Form", model);

        ImageValidationResult? imageResult = null;
        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            imageResult = await _imageService.ValidateAndReadAsync(model.ImageFile);
            if (!imageResult.Success)
            {
                ModelState.AddModelError(nameof(model.ImageFile), imageResult.Error!);
                return View("Form", model);
            }
        }

        var result = await _catalogService.CreateProductAsync(MapToEntity(model), imageResult);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _catalogService.GetProductDetailsAsync(id, includeHiddenReviews: true);
        if (product == null)
            return NotFound();

        var vm = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            SKU = product.SKU,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            CategoryId = product.CategoryId,
            DialColour = product.DialColour,
            StrapMaterial = product.StrapMaterial,
            CaseSizeMm = product.CaseSizeMm,
            WaterResistance = product.WaterResistance,
            IsActive = product.IsActive,
            HasExistingImage = product.Image != null,
            Categories = await _catalogService.GetCategoriesAsync()
        };
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductFormViewModel model)
    {
        model.Categories = await _catalogService.GetCategoriesAsync();
        if (!ModelState.IsValid)
            return View("Form", model);

        ImageValidationResult? imageResult = null;
        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            imageResult = await _imageService.ValidateAndReadAsync(model.ImageFile);
            if (!imageResult.Success)
            {
                ModelState.AddModelError(nameof(model.ImageFile), imageResult.Error!);
                return View("Form", model);
            }
        }

        var result = await _catalogService.UpdateProductAsync(MapToEntity(model), imageResult);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _catalogService.DeleteOrDeactivateProductAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private static Product MapToEntity(ProductFormViewModel m) => new()
    {
        Id = m.Id,
        Name = m.Name,
        SKU = m.SKU,
        Description = m.Description,
        Price = m.Price,
        Stock = m.Stock,
        CategoryId = m.CategoryId,
        DialColour = m.DialColour,
        StrapMaterial = m.StrapMaterial,
        CaseSizeMm = m.CaseSizeMm,
        WaterResistance = m.WaterResistance,
        IsActive = m.IsActive
    };
}
