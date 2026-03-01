using System.Collections.Generic;
using System.Threading.Tasks;

namespace CommuneX.Services.Presence
{
    public interface IPresenceTracker
    {
        /// <summary>
        /// Gọi khi 1 connection mới của userId được mở.
        /// Trả về true nếu đây là connection đầu tiên (user vừa online).
        /// </summary>
        Task<bool> UserConnectedAsync(string userId, string connectionId);

        /// <summary>
        /// Gọi khi 1 connection của userId bị đóng.
        /// Trả về true nếu đây là connection cuối cùng (user vừa offline).
        /// </summary>
        Task<bool> UserDisconnectedAsync(string userId, string connectionId);

        /// <summary>
        /// Lấy danh sách userId đang online.
        /// </summary>
        Task<IReadOnlyList<string>> GetOnlineUsersAsync();
    }
}
