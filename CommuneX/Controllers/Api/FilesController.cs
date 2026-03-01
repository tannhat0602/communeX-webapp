using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CommuneX.Services.Uploads;

namespace CommuneX.Controllers.Api;

[ApiController]
[Route("api/files")]
[Authorize]
public sealed class FilesController : ControllerBase
{
    private readonly IFileStorage _storage;

    public FilesController(IFileStorage storage)
    {
        _storage = storage;
    }

    [HttpPost("images")]
    [RequestSizeLimit(6 * 1024 * 1024)] // tránh Kestrel chặn trước
    public async Task<IActionResult> UploadImage([FromForm] IFormFile file, CancellationToken ct)
    {
        try
        {
            var result = await _storage.SaveImageAsync(file, ct);
            return Ok(new
            {
                url = result.Url,
                fileName = result.FileName,
                size = result.Size,
                contentType = result.ContentType
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] string url, CancellationToken ct)
    {
        var ok = await _storage.DeleteAsync(url, ct);
        return ok ? Ok(new { ok = true }) : BadRequest(new { ok = false });
    }
}
