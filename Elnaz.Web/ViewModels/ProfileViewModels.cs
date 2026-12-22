using System.ComponentModel.DataAnnotations;
using Elnaz.Web.Models.Entities;

namespace Elnaz.Web.ViewModels;

public class ProfileDashboardViewModel
{
    public string Email { get; set; } = string.Empty;
    public ProfileEditViewModel Profile { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
}

public class ProfileEditViewModel
{
    [Required, MaxLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone, MaxLength(20)]
    [Display(Name = "Primary Phone")]
    public string? PhoneNumber { get; set; }

    [Phone, MaxLength(20)]
    [Display(Name = "Secondary Phone")]
    public string? SecondaryPhone { get; set; }
}

public class AddressFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    [Display(Name = "Address Label (e.g. Home, Office)")]
    public string Label { get; set; } = "Home";

    [Required, MaxLength(120)]
    [Display(Name = "Recipient Name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required, Phone, MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    [Display(Name = "Address Line 1")]
    public string AddressLine1 { get; set; } = string.Empty;

    [MaxLength(250)]
    [Display(Name = "Address Line 2 (Optional)")]
    public string? AddressLine2 { get; set; }

    [Required, MaxLength(80)]
    public string City { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Province { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "Postal Code")]
    public string? PostalCode { get; set; }

    [Display(Name = "Set as default delivery address")]
    public bool IsDefault { get; set; }
}
