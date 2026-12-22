using System.Security.Claims;
using Elnaz.Web.Services;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Elnaz.Web.Controllers;

public class ShopController : Controller
{
    private readonly ICatalogService _catalogService;
    private readonly IReviewService _reviewService;

    public ShopController(ICatalogService catalogService, IReviewService reviewService)
    {
        _catalogService = catalogService;
        _reviewService = reviewService;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, string? sortBy)
    {
        var categories = await _catalogService.GetCategoriesAsync();
        var products = await _catalogService.GetProductsAsync(search, categoryId, sortBy, includeInactive: false);

        var vm = new ShopIndexViewModel
        {
            Search = search,
            CategoryId = categoryId,
            SortBy = sortBy,
            Categories = categories,
            Products = products
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _catalogService.GetProductDetailsAsync(id, includeHiddenReviews: false);
        if (product == null || (!product.IsActive && !User.IsInRole("Admin")))
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canReview = userId != null && await _reviewService.CanUserReviewProductAsync(userId, id);

        var reviews = product.Reviews.Where(r => !r.IsHidden).ToList();
        var avgRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0.0;

        var vm = new ProductDetailViewModel
        {
            Product = product,
            CanReview = canReview,
            AverageRating = avgRating,
            ReviewCount = reviews.Count,
            NewReview = new ReviewFormViewModel { ProductId = product.Id }
        };

        return View(vm);
    }
}
