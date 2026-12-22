using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public class CartItem
{
    public int Id { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Range(1, 100)]
    public int Quantity { get; set; }
}
