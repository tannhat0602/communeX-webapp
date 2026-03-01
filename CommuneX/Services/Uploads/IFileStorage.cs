using Microsoft.AspNetCore.Http;

namespace CommuneX.Services.Uploads;

public interface IFileStorage
{
    Task<StoredFileResult> SaveImageAsync(IFormFile file, CancellationToken ct);
    Task<bool> DeleteAsync(string publicUrl, CancellationToken ct);
}

public sealed record StoredFileResult(
    string Url,
    string FileName,
    long Size,
    string ContentType
);
