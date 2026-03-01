using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CommuneX.Services
{
    public class TranslationService : ITranslationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TranslationService> _logger;

        public TranslationService(HttpClient httpClient, ILogger<TranslationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;

            if (_httpClient.BaseAddress == null)
            {
                _httpClient.BaseAddress = new Uri("https://api.mymemory.translated.net/");
            }

            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        public async Task<string> TranslateAsync(
            string sourceText,
            string targetLanguage,
            string? sourceLanguage = null)
        {
            if (string.IsNullOrWhiteSpace(sourceText))
                return string.Empty;

            // Xây from/to
            var (from, to) = BuildLangPair(sourceText, sourceLanguage, targetLanguage);

            // Nếu không xác định được hoặc from == to thì thôi giữ nguyên
            if (string.IsNullOrWhiteSpace(to) || from == to)
                return sourceText;

            try
            {
                var url =
                    "get" +
                    $"?q={Uri.EscapeDataString(sourceText)}" +
                    $"&langpair={from}|{to}";

                using var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("responseData", out var responseData) &&
                    responseData.TryGetProperty("translatedText", out var translatedElement))
                {
                    var translated = translatedElement.GetString();
                    return string.IsNullOrWhiteSpace(translated) ? sourceText : translated;
                }

                return sourceText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gọi MyMemory translation API.");
                return sourceText; // fallback
            }
        }

        // ---- Helpers -----------------------------------------------------

        private static (string from, string to) BuildLangPair(
            string sourceText,
            string? sourceLanguage,
            string? targetLanguage)
        {
            var to = NormalizeLanguageCode(targetLanguage, "vi");

            string from;

            // Auto detect
            if (string.IsNullOrWhiteSpace(sourceLanguage) ||
                sourceLanguage.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                // Rất đơn giản: nếu toàn ASCII → đoán English, ngược lại đoán Vietnamese
                from = LooksLikeEnglish(sourceText) ? "en" : "vi";
            }
            else
            {
                from = NormalizeLanguageCode(sourceLanguage, "en");
            }

            return (from, to);
        }

        private static string NormalizeLanguageCode(string? code, string defaultCode)
        {
            code = (code ?? string.Empty).Trim().ToLowerInvariant();

            if (code.StartsWith("vi"))
                return "vi";

            if (code.StartsWith("en"))
                return "en";

            if (code.StartsWith("zh") || code.StartsWith("cn"))
                return "zh-CN"; // Trung giản thể

            if (code.StartsWith("ja") || code == "jp")
                return "ja";     // Nhật

            return defaultCode;
        }

        private static bool LooksLikeEnglish(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            foreach (var ch in text)
            {
                if (ch > 127) // có ký tự unicode → nhiều khả năng không phải English
                    return false;
            }
            return true;
        }
    }
}
