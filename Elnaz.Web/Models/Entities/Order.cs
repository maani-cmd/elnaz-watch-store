using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Processing = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}

public class Order
{
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal TotalAmount { get; set; }

    // Snapshot of delivery address at time of order
    [Required, MaxLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ShippingPhone { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string ShippingAddressLine1 { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? ShippingAddressLine2 { get; set; }

    [Required, MaxLength(80)]
    public string ShippingCity { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string ShippingProvince { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? ShippingPostalCode { get; set; }

    public bool StockRestored { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}
