using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CommuneX.Controllers
{
    [Route("Upload")]
    public class UploadController : Controller
    {
        private readonly IWebHostEnvironment _env;

        public UploadController(IWebHostEnvironment env)
        {
            _env = env;
        }

        private async Task<string> SaveToWwwrootAsync(IFormFile file, string folderUnderWwwroot)
        {
            // folderUnderWwwroot: "uploads/images" | "uploads/files" | "voices"
            var wwwroot = _env.WebRootPath;
            if (string.IsNullOrWhiteSpace(wwwroot))
                throw new InvalidOperationException("WebRootPath is null. Hãy kiểm tra UseStaticFiles + wwwroot.");

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = "";

            var safeExt = ext.Length > 10 ? "" : ext; // tránh ext quá dài
            var fileName = $"{Guid.NewGuid():N}{safeExt}";

            var dir = Path.Combine(wwwroot, folderUnderWwwroot.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(dir);

            var savePath = Path.Combine(dir, fileName);
            using (var stream = new FileStream(savePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // URL public
            var urlFolder = "/" + folderUnderWwwroot.Trim('/'); // "/uploads/images"
            return $"{urlFolder}/{fileName}";
        }

        // ===================== IMAGE =====================
        [HttpPost("Image")]
        [RequestSizeLimit(20 * 1024 * 1024)] // 20MB
        public async Task<IActionResult> UploadImage([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Không có file");

            if (string.IsNullOrWhiteSpace(file.ContentType) || !file.ContentType.StartsWith("image/"))
                return BadRequest("Chỉ cho phép upload ảnh");

            var url = await SaveToWwwrootAsync(file, "uploads/images");
            return Content(url); // trả về text để JS đọc res.text()
        }

        // ===================== FILE (any) =====================
        [HttpPost("File")]
        [RequestSizeLimit(50 * 1024 * 1024)] // 50MB
        public async Task<IActionResult> UploadFile([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Không có file");

            // (tuỳ chọn) chặn exe, bat...
            var blockedExts = new[] { ".exe", ".bat", ".cmd", ".msi", ".js", ".vbs" };
            var ext = (Path.GetExtension(file.FileName) ?? "").ToLowerInvariant();
            if (blockedExts.Contains(ext))
                return BadRequest("File bị chặn");

            var url = await SaveToWwwrootAsync(file, "uploads/files");
            return Content(url);
        }

        // ===================== VOICE =====================
        [HttpPost("Voice")]
        [RequestSizeLimit(20 * 1024 * 1024)] // 20MB
        public async Task<IActionResult> UploadVoice([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Không có file");

            // MediaRecorder đôi khi gửi content-type có codecs => dùng StartsWith
            var ct = (file.ContentType ?? "").ToLowerInvariant();
            var ok = ct.StartsWith("audio/webm") || ct.StartsWith("audio/ogg") || ct.StartsWith("audio/wav") || ct.StartsWith("audio/mpeg");
            if (!ok)
                return BadRequest("File voice không hợp lệ");

            var url = await SaveToWwwrootAsync(file, "voices");
            return Content(url);
        }
    }
}
