// File: Services/ISummaryService.cs

namespace CommuneX.Services
{
    public interface ISummaryService
    {
        /// <summary>
        /// Gửi lịch sử chat đến mô hình AI để tạo bản tóm tắt.
        /// </summary>
        /// <param name="messageContents">Danh sách các tin nhắn đã được định dạng (VD: User (Time): Content)</param>
        /// <param name="maxTokens">Giới hạn độ dài của bản tóm tắt.</param>
        /// <returns>Bản tóm tắt nội dung chat.</returns>
        Task<string> SummarizeChatHistory(IEnumerable<string> messageContents, int maxTokens = 500);
    }
}