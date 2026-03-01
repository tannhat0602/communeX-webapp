using CommuneX.Data;
using CommuneX.Services.Presence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace CommuneX.Hubs
{
    // Nếu dự án bạn chưa bật authentication/authorization thì có thể tạm bỏ [Authorize]
    [Authorize]
    public class VoiceHub : Hub
    {
        private readonly ILogger<VoiceHub> _logger;
        private readonly IRoomParticipantTracker _roomTracker;
        private readonly UserManager<ApplicationUser> _userManager;

        public VoiceHub(
    ILogger<VoiceHub> logger,
    IRoomParticipantTracker roomTracker,
    UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _roomTracker = roomTracker;
            _userManager = userManager;
        }

        private async Task<string> GetDisplayNameAsync()
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrWhiteSpace(userId)) return "Ẩn danh";

            var u = await _userManager.Users.AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => new { x.DisplayName, x.UserName, x.Email })
                .FirstOrDefaultAsync();

            if (u == null) return "Ẩn danh";
            if (!string.IsNullOrWhiteSpace(u.DisplayName)) return u.DisplayName;
            if (!string.IsNullOrWhiteSpace(u.UserName) && !u.UserName.Contains('@')) return u.UserName;
            if (!string.IsNullOrWhiteSpace(u.Email)) return u.Email.Split('@')[0];
            return "Ẩn danh";
        }


        public async Task JoinVoiceRoom(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                _logger.LogWarning("JoinVoiceRoom: empty roomId from {Conn}", Context.ConnectionId);
                return;
            }

            var userId = Context.UserIdentifier;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);

            var displayName = await GetDisplayNameAsync();
            await _roomTracker.JoinVoiceRoomAsync(roomId, userId, displayName, Context.ConnectionId);

            var participants = await _roomTracker.GetVoiceParticipantsAsync(roomId);
            await Clients.Group(roomId).SendAsync("VoiceParticipantsUpdated", roomId, participants);
        }


        public async Task LeaveVoiceRoom(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                _logger.LogWarning("LeaveVoiceRoom: empty roomId from {Conn}", Context.ConnectionId);
                return;
            }

            var userId = Context.UserIdentifier;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);

            await _roomTracker.LeaveVoiceRoomAsync(roomId, userId, Context.ConnectionId);

            var participants = await _roomTracker.GetVoiceParticipantsAsync(roomId);
            await Clients.Group(roomId).SendAsync("VoiceParticipantsUpdated", roomId, participants);
        }

        public async Task SendVoice(string roomId, string dataUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(roomId))
                {
                    _logger.LogWarning("SendVoice: empty roomId from {Conn}", Context.ConnectionId);
                    return;
                }

                if (string.IsNullOrWhiteSpace(dataUrl))
                {
                    _logger.LogWarning("SendVoice: empty dataUrl from {Conn} room {Room}", Context.ConnectionId, roomId);
                    return;
                }

                // Không decode gì hết, bắn thẳng dataUrl sang các client khác
                _logger.LogDebug("SendVoice: {Len} chars from {Conn} room {Room}",
                    dataUrl.Length, Context.ConnectionId, roomId);

                await Clients.OthersInGroup(roomId).SendAsync("ReceiveVoice", dataUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendVoice: exception in hub for {Conn}", Context.ConnectionId);
                throw;
            }
        }
        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var impacts = await _roomTracker.ConnectionClosedAsync(Context.ConnectionId);

            foreach (var impact in impacts)
            {
                if (impact.Scope == "voice")
                {
                    var participants = await _roomTracker.GetVoiceParticipantsAsync(impact.RoomKey);
                    await Clients.Group(impact.RoomKey).SendAsync("VoiceParticipantsUpdated", impact.RoomKey, participants);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }


    }
}
