using Microsoft.Extensions.Options;

namespace CommuneX.Services.Uploads;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly UploadOptions _opt;

    public LocalFileStorage(IOptions<UploadOptions> opt)
    {
        _opt = opt.Value;
    }

    public async Task<StoredFileResult> SaveImageAsync(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            throw new InvalidOperationException("File rỗng.");

        if (file.Length > _opt.MaxBytes)
            throw new InvalidOperationException("File quá lớn.");

        var contentType = (file.ContentType ?? "").Trim().ToLowerInvariant();
        if (_opt.AllowedImageTypes == null || !_opt.AllowedImageTypes.Contains(contentType))
            throw new InvalidOperationException("Loại file không hợp lệ.");

        // Tạo folder theo năm/tháng
        var now = DateTime.UtcNow;
        var relFolder = Path.Combine("uploads", now.Year.ToString(), now.Month.ToString("00"));
        var absFolder = Path.Combine(_opt.RootFolder.Replace("wwwroot/uploads", "wwwroot"), relFolder);

        Directory.CreateDirectory(absFolder);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext)) ext = GuessExt(contentType);

        var safeName = $"{Guid.NewGuid():N}{ext}";
        var absPath = Path.Combine(absFolder, safeName);

        await using (var stream = new FileStream(absPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, ct);
        }

        // public URL luôn bắt đầu từ /uploads/...
        var url = "/" + Path.Combine(relFolder, safeName).Replace("\\", "/");

        return new StoredFileResult(url, safeName, file.Length, contentType);
    }

    public Task<bool> DeleteAsync(string publicUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(publicUrl)) return Task.FromResult(false);
        if (!publicUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)) return Task.FromResult(false);

        var rel = publicUrl.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString());
        var abs = Path.Combine("wwwroot", rel);

        if (!File.Exists(abs)) return Task.FromResult(false);

        File.Delete(abs);
        return Task.FromResult(true);
    }

    private static string GuessExt(string contentType) => contentType switch
    {
        "image/png" => ".png",
        "image/jpeg" => ".jpg",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        _ => ".bin"
    };
}
