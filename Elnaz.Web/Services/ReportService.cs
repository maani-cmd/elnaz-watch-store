using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Services;

public record DashboardStats(
    int TotalCustomers,
    int TotalProducts,
    int TotalOrders,
    decimal TotalSales,
    int PendingOrders,
    List<Order> RecentOrders);

public record ProductSalesRow(int ProductId, string ProductName, string SKU, int UnitsSold, decimal Revenue);
public record OrderStatusRow(OrderStatus Status, int Count, decimal TotalValue);
public record DailySalesRow(DateTime Date, int OrderCount, decimal Revenue);

public interface IReportService
{
    Task<DashboardStats> GetDashboardStatsAsync();
    Task<List<DailySalesRow>> GetSalesByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<ProductSalesRow>> GetProductWiseSalesAsync();
    Task<List<OrderStatusRow>> GetOrderStatusReportAsync();
}

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var customerRoleId = await _context.Roles
            .Where(r => r.Name == DbSeeder.CustomerRole)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var totalCustomers = customerRoleId == null
            ? 0
            : await _context.UserRoles.CountAsync(ur => ur.RoleId == customerRoleId);

        var totalProducts = await _context.Products.CountAsync();
        var totalOrders = await _context.Orders.CountAsync();
        var totalSales = await _context.Orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
        var pendingOrders = await _context.Orders
            .CountAsync(o => o.Status == OrderStatus.Pending);

        var recentOrders = await _context.Orders
            .Include(o => o.User)
                .ThenInclude(u => u.Profile)
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .ToListAsync();

        return new DashboardStats(totalCustomers, totalProducts, totalOrders, totalSales, pendingOrders, recentOrders);
    }

    public async Task<List<DailySalesRow>> GetSalesByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var end = endDate.Date.AddDays(1);

        var orders = await _context.Orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.CreatedAt >= start && o.CreatedAt < end)
            .Select(o => new { o.CreatedAt, o.TotalAmount })
            .ToListAsync();

        return orders
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new DailySalesRow(g.Key, g.Count(), g.Sum(x => x.TotalAmount)))
            .OrderByDescending(r => r.Date)
            .ToList();
    }

    public async Task<List<ProductSalesRow>> GetProductWiseSalesAsync()
    {
        var items = await _context.OrderItems
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
            .Select(oi => new { oi.ProductId, oi.ProductName, oi.ProductSKU, oi.Quantity, oi.LineTotal })
            .ToListAsync();

        return items
            .GroupBy(x => new { x.ProductId, x.ProductName, x.ProductSKU })
            .Select(g => new ProductSalesRow(
                g.Key.ProductId,
                g.Key.ProductName,
                g.Key.ProductSKU,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.LineTotal)))
            .OrderByDescending(r => r.Revenue)
            .ToListAsyncSafe();
    }

    public async Task<List<OrderStatusRow>> GetOrderStatusReportAsync()
    {
        var orders = await _context.Orders
            .Select(o => new { o.Status, o.TotalAmount })
            .ToListAsync();

        return orders
            .GroupBy(o => o.Status)
            .Select(g => new OrderStatusRow(g.Key, g.Count(), g.Sum(x => x.TotalAmount)))
            .OrderBy(r => r.Status)
            .ToList();
    }
}

internal static class EnumerableExtensions
{
    public static List<T> ToListAsyncSafe<T>(this IEnumerable<T> source) => source.ToList();
}
