namespace CommuneX.Services.Uploads;

public sealed class UploadOptions
{
    public long MaxBytes { get; set; } = 5 * 1024 * 1024;
    public string[] AllowedImageTypes { get; set; } = Array.Empty<string>();
    public string RootFolder { get; set; } = "wwwroot/uploads";
}
