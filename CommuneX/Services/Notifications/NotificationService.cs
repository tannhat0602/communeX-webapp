using System;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models.Notifications;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using CommuneX.Hubs;

namespace CommuneX.Services.Notifications
{
    public interface INotificationService
    {
        Task<AppNotification> CreateAsync(AppNotification n, bool pushRealtime = true);
        Task<int> CountUnreadAsync(string userId);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHubContext<NotificationHub> _hub;

        public NotificationService(ApplicationDbContext db, IHubContext<NotificationHub> hub)
        {
            _db = db;
            _hub = hub;
        }

        public async Task<AppNotification> CreateAsync(AppNotification n, bool pushRealtime = true)
        {
            _db.Notifications.Add(n);
            await _db.SaveChangesAsync();

            if (pushRealtime)
            {
                var dto = new NotificationDto
                {
                    id = n.Id,
                    type = (int)n.Type,
                    title = n.Title,
                    body = n.Body,
                    url = n.Url,
                    createdAtIso = n.CreatedAt.ToString("o"),
                    isRead = n.IsRead,
                    actorUserId = n.ActorUserId
                };

                // group theo user
                await _hub.Clients.Group($"u-{n.UserId}").SendAsync("notify:new", dto);

                // gửi luôn unread count để update badge
                var unread = await CountUnreadAsync(n.UserId);
                await _hub.Clients.Group($"u-{n.UserId}").SendAsync("notify:unreadCount", unread);
            }

            return n;
        }

        public Task<int> CountUnreadAsync(string userId)
            => _db.Notifications.CountAsync(x => x.UserId == userId && !x.IsRead);
    }
}
