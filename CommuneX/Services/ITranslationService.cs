using System.Threading.Tasks;

namespace CommuneX.Services
{
    public interface ITranslationService
    {
        Task<string> TranslateAsync(
            string sourceText,
            string targetLanguage,
            string? sourceLanguage = null);
    }
}
