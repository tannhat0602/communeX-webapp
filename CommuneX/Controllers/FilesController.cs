using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    public FilesController(IWebHostEnvironment env) => _env = env;

    [HttpPost("images")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> UploadImage([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest(new { error = "No file" });
        if (!file.ContentType.StartsWith("image/")) return BadRequest(new { error = "Only images allowed" });

        var uploads = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);

        var ext = Path.GetExtension(file.FileName);
        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(uploads, name);

        await using var fs = System.IO.File.Create(path);
        await file.CopyToAsync(fs);

        var url = $"/uploads/{name}";
        return Ok(new { url });
    }

    [HttpPost("any")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> UploadAny([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest(new { error = "No file" });

        var uploads = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);

        var ext = Path.GetExtension(file.FileName);
        var name = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(uploads, name);

        await using var fs = System.IO.File.Create(path);
        await file.CopyToAsync(fs);

        var url = $"/uploads/{name}";
        return Ok(new { url, fileName = file.FileName, size = file.Length, contentType = file.ContentType });
    }
}
