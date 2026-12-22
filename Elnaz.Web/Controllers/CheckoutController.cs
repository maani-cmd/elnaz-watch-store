using System.Security.Claims;
using Elnaz.Web.Data;
using Elnaz.Web.Services;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICartService _cartService;
    private readonly IOrderService _orderService;

    public CheckoutController(ApplicationDbContext context, ICartService cartService, IOrderService orderService)
    {
        _context = context;
        _cartService = cartService;
        _orderService = orderService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var stockCheck = await _cartService.ValidateCartStockAsync(CurrentUserId);
        if (!stockCheck.Success)
        {
            TempData["Error"] = stockCheck.Message;
            return RedirectToAction("Index", "Cart");
        }

        var cart = await _cartService.GetOrCreateCartAsync(CurrentUserId);
        var addresses = await _context.Addresses
            .Where(a => a.UserId == CurrentUserId)
            .OrderByDescending(a => a.IsDefault)
            .ToListAsync();

        var vm = new CheckoutViewModel
        {
            Addresses = addresses,
            SelectedAddressId = addresses.FirstOrDefault()?.Id ?? 0,
            Items = cart.Items.ToList(),
            Totals = _cartService.CalculateTotals(cart.Items)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        if (model.SelectedAddressId <= 0)
        {
            TempData["Error"] = "Please add and select a delivery address first.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _orderService.PlaceOrderAsync(CurrentUserId, model.SelectedAddressId);
        if (!result.Success || result.Order == null)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction("Index", "Cart");
        }

        TempData["Success"] = $"Order {result.Order.OrderNumber} placed! Pay Cash on Delivery.";
        return RedirectToAction("Details", "Orders", new { id = result.Order.Id });
    }
}
