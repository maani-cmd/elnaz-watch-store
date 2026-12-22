using System.ComponentModel.DataAnnotations;
using Elnaz.Web.Models.Entities;

namespace Elnaz.Web.ViewModels;

public class ShopIndexViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? SortBy { get; set; }
    public List<Category> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public class ProductDetailViewModel
{
    public Product Product { get; set; } = null!;
    public bool CanReview { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public ReviewFormViewModel NewReview { get; set; } = new();
}

public class ReviewFormViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [Required, MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string SKU { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 10_000_000)]
    [Display(Name = "Price (PKR)")]
    public decimal Price { get; set; }

    [Range(0, 100_000)]
    public int Stock { get; set; }

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required, MaxLength(60)]
    [Display(Name = "Dial Colour")]
    public string DialColour { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    [Display(Name = "Strap Material")]
    public string StrapMaterial { get; set; } = string.Empty;

    [Range(16, 55)]
    [Display(Name = "Case Size (mm)")]
    public int CaseSizeMm { get; set; } = 32;

    [Required, MaxLength(50)]
    [Display(Name = "Water Resistance")]
    public string WaterResistance { get; set; } = "3 ATM";

    [Display(Name = "Active (visible in store)")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Watch Image (JPG, PNG, WEBP up to 2 MB)")]
    public IFormFile? ImageFile { get; set; }

    public bool HasExistingImage { get; set; }
    public List<Category> Categories { get; set; } = new();
}
