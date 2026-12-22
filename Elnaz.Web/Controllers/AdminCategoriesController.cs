using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elnaz.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminCategoriesController : Controller
{
    private readonly ICatalogService _catalogService;

    public AdminCategoriesController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _catalogService.GetCategoriesAsync();
        return View(categories);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _catalogService.CreateCategoryAsync(new Category
        {
            Name = model.Name,
            Description = model.Description
        });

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
        var category = await _catalogService.GetCategoryByIdAsync(id);
        if (category == null)
            return NotFound();

        return View("Form", new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _catalogService.UpdateCategoryAsync(new Category
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description
        });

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
        var result = await _catalogService.DeleteCategoryAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
