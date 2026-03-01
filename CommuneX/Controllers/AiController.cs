using System;
using System.Threading.Tasks;
using CommuneX.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CommuneX.Controllers.Api
{
    [Authorize]
    [ApiController]
    [Route("api/v1/[controller]")]
    public class AiController : ControllerBase
    {
        private readonly ITranslationService _translationService;
        private readonly ILogger<AiController> _logger;

        public AiController(ITranslationService translationService, ILogger<AiController> logger)
        {
            _translationService = translationService;
            _logger = logger;
        }

        public class TranslationRequest
        {
            public string Text { get; set; } = string.Empty;
            public string TargetLanguage { get; set; } = "vi";
            public string SourceLanguage { get; set; } = "auto"; // "auto" / "vi" / "en" / "zh-CN" / "ja"
        }


        [HttpPost("translate")]
        public async Task<IActionResult> Translate([FromBody] TranslationRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest(new { error = "Text is required." });
            }

            var targetLang = string.IsNullOrWhiteSpace(request.TargetLanguage)
                ? "vi"
                : request.TargetLanguage;

            var sourceLang = string.IsNullOrWhiteSpace(request.SourceLanguage)
                ? "auto"
                : request.SourceLanguage;

            try
            {
                var result = await _translationService.TranslateAsync(
                    request.Text,
                    targetLang,
                    sourceLang
                );

                return Ok(new
                {
                    translation = result,
                    targetLanguage = targetLang
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý yêu cầu dịch.");
                return StatusCode(500, new { error = "Translation service error." });
            }
        }

    }
}
