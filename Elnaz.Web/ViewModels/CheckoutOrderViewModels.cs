using System.ComponentModel.DataAnnotations;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;

namespace Elnaz.Web.ViewModels;

public class CartIndexViewModel
{
    public Cart Cart { get; set; } = null!;
    public CartTotals Totals { get; set; } = new(0, 0, 0);
}

public class CheckoutViewModel
{
    public List<Address> Addresses { get; set; } = new();

    [Required(ErrorMessage = "Please select a delivery address.")]
    [Display(Name = "Delivery Address")]
    public int SelectedAddressId { get; set; }

    public List<CartItem> Items { get; set; } = new();
    public CartTotals Totals { get; set; } = new(0, 0, 0);
}
