namespace Elnaz.Web.Services;

public record ImageValidationResult(
    bool Success,
    string? Error,
    byte[]? Data = null,
    string? ContentType = null,
    string? FileName = null);

public interface IImageService
{
    Task<ImageValidationResult> ValidateAndReadAsync(IFormFile file);
}

public class ImageService : IImageService
{
    public const int MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    public async Task<ImageValidationResult> ValidateAndReadAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return new ImageValidationResult(false, "Please select an image file.");

        if (file.Length > MaxFileSizeBytes)
            return new ImageValidationResult(false, "Image size must not exceed 2 MB.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var bytes = ms.ToArray();

        var detectedContentType = DetectImageContentType(bytes);
        if (detectedContentType == null)
            return new ImageValidationResult(false, "Only valid JPG, PNG, or WEBP images are allowed.");

        var safeName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(safeName))
            safeName = "watch-image";

        return new ImageValidationResult(true, null, bytes, detectedContentType, safeName);
    }

    public static string? DetectImageContentType(ReadOnlySpan<byte> bytes)
    {
        // JPEG: FF D8 FF
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            return "image/png";

        // WEBP: "RIFF" .... "WEBP"
        if (bytes.Length >= 12 &&
            bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F' &&
            bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P')
            return "image/webp";

        return null;
    }
}
