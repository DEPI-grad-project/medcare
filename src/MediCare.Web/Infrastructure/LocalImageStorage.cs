using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace MediCare.Web.Infrastructure;

public interface IImageStorage
{
    Task<(bool Success, string? Url, string? Error)> SaveImageAsync(
        IFormFile file,
        string subfolder,
        string? existingUrl = null,
        CancellationToken ct = default);

    void DeleteIfLocalUpload(string? relativeUrl);
}

public sealed class LocalImageStorage : IImageStorage
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly string _uploadsRoot;

    public LocalImageStorage(IWebHostEnvironment env)
    {
        _uploadsRoot = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
    }

    public async Task<(bool Success, string? Url, string? Error)> SaveImageAsync(
        IFormFile file,
        string subfolder,
        string? existingUrl = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return (false, null, "Please select an image file.");

        if (file.Length > MaxFileSizeBytes)
            return (false, null, "Image size must not exceed 5 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return (false, null, "Only JPG, PNG, and WEBP images are allowed.");

        if (!AllowedContentTypes.Contains(file.ContentType))
            return (false, null, "Invalid image content type.");

        var targetDir = Path.Combine(_uploadsRoot, subfolder);
        Directory.CreateDirectory(targetDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(targetDir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, ct);
        }

        DeleteIfLocalUpload(existingUrl);

        var publicUrl = $"/uploads/{subfolder}/{fileName}";
        return (true, publicUrl, null);
    }

    public void DeleteIfLocalUpload(string? relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl) || !relativeUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        var relativePath = relativeUrl["/uploads/".Length..].Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_uploadsRoot, relativePath);

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }
}