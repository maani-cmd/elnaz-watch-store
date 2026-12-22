using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public class CustomerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(20)]
    public string? SecondaryPhone { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
