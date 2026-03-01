using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using CommuneX.Data;
using CommuneX.Models.Direct;

namespace CommuneX.Hubs
{
    [Authorize]
    public class DirectHub : Hub
    {
        private readonly ApplicationDbContext _db;
        public DirectHub(ApplicationDbContext db) => _db = db;

        private string? UserId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        private async Task<bool> IsParticipantAsync(int threadId, string userId)
        {
            var t = await _db.DirectThreads
                .Where(x => x.Id == threadId)
                .Select(x => new { x.User1Id, x.User2Id })
                .FirstOrDefaultAsync();
            return t != null && (t.User1Id == userId || t.User2Id == userId);
        }

        public async Task JoinThread(int threadId)
        {
            if (UserId == null || !await IsParticipantAsync(threadId, UserId))
                throw new HubException("Not allowed");

            await Groups.AddToGroupAsync(Context.ConnectionId, $"dm-{threadId}");
        }

        public async Task SendDirectMessage(int threadId, string text)
        {
            if (UserId == null || string.IsNullOrWhiteSpace(text)) return;
            if (!await IsParticipantAsync(threadId, UserId))
                throw new HubException("Not allowed");

            var msg = new DirectMessage
            {
                ThreadId = threadId,
                UserId = UserId,
                Content = text.Trim(),
                Timestamp = DateTime.UtcNow
            };
            _db.DirectMessages.Add(msg);
            await _db.SaveChangesAsync();

            // phát cho group
            await Clients.Group($"dm-{threadId}")
                .SendAsync("ReceiveDirectMessage", new
                {
                    id = msg.Id,
                    threadId,
                    authorId = UserId,
                    userName = Context.User?.Identity?.Name ?? "Ẩn danh",
                    userEmail = Context.User?.FindFirst(ClaimTypes.Email)?.Value ?? "",
                    avatarUrl = (string?)null, // tuỳ bạn có field AvatarUrl
                    text = msg.Content,
                    iso = msg.Timestamp.ToUniversalTime().ToString("o"),
                    updatedIso = (string?)null,
                    isDeleted = false
                });
        }

        public async Task EditDirectMessage(int id, string text)
        {
            if (UserId == null) return;
            var m = await _db.DirectMessages.FindAsync(id);
            if (m == null || m.UserId != UserId) return;

            m.Content = text.Trim();
            m.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            await Clients.Group($"dm-{m.ThreadId}")
                .SendAsync("DirectMessageEdited", new
                {
                    id = m.Id,
                    text = m.Content,
                    updatedIso = m.UpdatedAt?.ToUniversalTime().ToString("o")
                });
        }

        public async Task DeleteDirectMessage(int id)
        {
            if (UserId == null) return;
            var m = await _db.DirectMessages.FindAsync(id);
            if (m == null || m.UserId != UserId) return;

            m.IsDeleted = true;
            await _db.SaveChangesAsync();

            await Clients.Group($"dm-{m.ThreadId}")
                .SendAsync("DirectMessageDeleted", new { id = m.Id });
        }
    }
}
