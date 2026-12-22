using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elnaz.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminOrdersController : Controller
{
    private readonly IOrderService _orderService;

    public AdminOrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    public async Task<IActionResult> Index(OrderStatus? status, string? search)
    {
        ViewBag.SelectedStatus = status;
        ViewBag.Search = search;
        var orders = await _orderService.GetAllOrdersForAdminAsync(status, search);
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _orderService.GetOrderDetailsForAdminAsync(id);
        if (order == null)
            return NotFound();

        ViewBag.AllowedNextStatuses = OrderService.GetAllowedNextStatuses(order.Status);
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
    {
        var result = await _orderService.UpdateOrderStatusAsync(id, newStatus);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePaymentStatus(int id, PaymentStatus paymentStatus)
    {
        var result = await _orderService.UpdatePaymentStatusAsync(id, paymentStatus);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
