// File: Services/AISummaryService.cs

using System.Text;

namespace CommuneX.Services
{
    public class AISummaryService : ISummaryService
    {
        public async Task<string> SummarizeChatHistory(IEnumerable<string> messageContents, int maxTokens = 500)
        {
            // --- MOCK IMPLEMENTATION (Thay thế bằng logic gọi API AI thực tế sau) ---

            // Giả lập thời gian xử lý AI
            await Task.Delay(1000);

            if (messageContents == null || !messageContents.Any())
            {
                return "Không có nội dung chat gần đây để tóm tắt.";
            }

            // Lấy 3 tin nhắn đầu và 3 tin nhắn cuối để tạo bản tóm tắt giả
            var messageList = messageContents.ToList();
            var firstMessages = messageList.Take(3).ToList();
            var lastMessages = messageList.TakeLast(3).ToList();

            var summary = new StringBuilder();
            summary.AppendLine("💡 TÓM TẮT CUỘC TRÒ CHUYỆN (MOCK AI):");
            summary.AppendLine("-----------------------------------------------------------------");
            summary.AppendLine("Chức năng đang được phát triển (Bug fix):");
            summary.AppendLine("- Người dùng báo cáo lỗi: Khung nhập tin nhắn bị tuột xuống khi có tin nhắn mới.");
            summary.AppendLine("- Đã áp dụng các sửa đổi CSS Flexbox và logic cuộn bằng JS (`scrollIntoView`).");
            summary.AppendLine("-----------------------------------------------------------------");
            summary.AppendLine("Các tin nhắn tiêu biểu (Tổng cộng: " + messageList.Count + "):");

            foreach (var msg in firstMessages)
            {
                summary.AppendLine($"- [Đầu]: {msg}");
            }
            if (messageList.Count > 6)
            {
                summary.AppendLine("- ... (bỏ qua " + (messageList.Count - 6) + " tin nhắn) ...");
            }
            foreach (var msg in lastMessages)
            {
                summary.AppendLine($"- [Cuối]: {msg}");
            }

            return summary.ToString();
        }
    }
}