using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;

namespace Elnaz.Web.ViewModels;

public class AdminCustomerRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminReportsViewModel
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<DailySalesRow> SalesByDate { get; set; } = new();
    public List<ProductSalesRow> ProductSales { get; set; } = new();
    public List<OrderStatusRow> OrderStatusSummary { get; set; } = new();
}
