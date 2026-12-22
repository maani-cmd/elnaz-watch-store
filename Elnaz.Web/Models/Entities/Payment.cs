using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public enum PaymentMethod
{
    CashOnDelivery = 0
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Cancelled = 2
}

public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public PaymentMethod Method { get; set; } = PaymentMethod.CashOnDelivery;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
}
