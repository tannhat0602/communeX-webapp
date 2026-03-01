using System;
using System.Threading.Tasks;
using CommuneX.Services.Presence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CommuneX.Hubs
{
    [Authorize]
    public class FriendsHub : Hub
    {
        private readonly IPresenceTracker _presenceTracker;

        public FriendsHub(IPresenceTracker presenceTracker)
        {
            _presenceTracker = presenceTracker;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            if (!string.IsNullOrEmpty(userId))
            {
                // true nếu đây là connection đầu tiên của user này
                var isFirst = await _presenceTracker.UserConnectedAsync(userId, Context.ConnectionId);

                // Gửi list đang online cho chính caller
                var onlineUsers = await _presenceTracker.GetOnlineUsersAsync();
                await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);

                // Nếu user này vừa từ offline -> online thì broadcast
                if (isFirst)
                {
                    await Clients.Others.SendAsync("UserIsOnline", userId);
                }
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var userId = Context.UserIdentifier;
            if (!string.IsNullOrEmpty(userId))
            {
                // true nếu connection cuối cùng vừa disconnect -> user offline
                var isOffline = await _presenceTracker.UserDisconnectedAsync(userId, Context.ConnectionId);
                if (isOffline)
                {
                    await Clients.Others.SendAsync("UserIsOffline", userId);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task GetOnlineUsers()
        {
            var onlineUsers = await _presenceTracker.GetOnlineUsersAsync();
            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
        }

        // các hàm cũ của FriendsHub (nếu có) bạn giữ nguyên bên dưới
    }
}
