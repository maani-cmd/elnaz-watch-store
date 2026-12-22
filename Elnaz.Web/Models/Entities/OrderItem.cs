using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // Snapshot of name and price at time of purchase
    [Required, MaxLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ProductSKU { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}
