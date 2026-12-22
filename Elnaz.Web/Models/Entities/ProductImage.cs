using System.ComponentModel.DataAnnotations;

namespace Elnaz.Web.Models.Entities;

public class ProductImage
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required, MaxLength(100)]
    public string ContentType { get; set; } = "image/png";

    [Required, MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public byte[] Data { get; set; } = Array.Empty<byte>();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
