using System.Diagnostics;
using Elnaz.Web.Models;
using Elnaz.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Elnaz.Web.Controllers;

public class HomeController : Controller
{
    private readonly ICatalogService _catalogService;

    public HomeController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _catalogService.GetCategoriesAsync();
        var featuredProducts = (await _catalogService.GetProductsAsync(sortBy: "newest"))
            .Take(8)
            .ToList();

        ViewBag.Categories = categories;
        return View(featuredProducts);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [Route("Home/StatusCode/{code:int}")]
    public IActionResult StatusCodePage(int code)
    {
        ViewBag.StatusCode = code;
        return View("StatusCode");
    }
}
