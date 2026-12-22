using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Elnaz.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminController : Controller
{
    private readonly IReportService _reportService;
    private readonly ApplicationDbContext _context;

    public AdminController(IReportService reportService, ApplicationDbContext context)
    {
        _reportService = reportService;
        _context = context;
    }

    public async Task<IActionResult> Dashboard()
    {
        var stats = await _reportService.GetDashboardStatsAsync();
        return View(stats);
    }

    public async Task<IActionResult> Customers()
    {
        var customerRoleId = await _context.Roles
            .Where(r => r.Name == DbSeeder.CustomerRole)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var customerIds = customerRoleId == null
            ? new List<string>()
            : await _context.UserRoles
                .Where(ur => ur.RoleId == customerRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync();

        var customers = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.Orders)
            .Where(u => customerIds.Contains(u.Id))
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminCustomerRowViewModel
            {
                Id = u.Id,
                FullName = u.Profile != null ? u.Profile.FullName : "(No Name)",
                Email = u.Email ?? string.Empty,
                Phone = u.Profile != null ? u.Profile.PhoneNumber : u.PhoneNumber,
                OrderCount = u.Orders.Count,
                TotalSpent = u.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAmount),
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return View(customers);
    }

    public async Task<IActionResult> CustomerOrders(string id)
    {
        var customer = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.Orders)
                .ThenInclude(o => o.Payment)
            .Include(u => u.Orders)
                .ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (customer == null)
            return NotFound();

        ViewBag.CustomerName = customer.Profile?.FullName ?? customer.Email;
        ViewBag.CustomerEmail = customer.Email;
        return View(customer.Orders.OrderByDescending(o => o.CreatedAt).ToList());
    }

    public async Task<IActionResult> Reports(DateTime? startDate, DateTime? endDate)
    {
        var end = (endDate ?? DateTime.UtcNow).Date;
        var start = (startDate ?? end.AddDays(-30)).Date;

        var vm = new AdminReportsViewModel
        {
            StartDate = start,
            EndDate = end,
            SalesByDate = await _reportService.GetSalesByDateRangeAsync(start, end),
            ProductSales = await _reportService.GetProductWiseSalesAsync(),
            OrderStatusSummary = await _reportService.GetOrderStatusReportAsync()
        };

        return View(vm);
    }
}
