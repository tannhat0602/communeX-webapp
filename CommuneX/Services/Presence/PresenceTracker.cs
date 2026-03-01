using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CommuneX.Services.Presence
{
    public class PresenceTracker : IPresenceTracker
    {
        // userId -> tập các connectionId đang mở
        private static readonly ConcurrentDictionary<string, HashSet<string>> _onlineUsers
            = new ConcurrentDictionary<string, HashSet<string>>();

        private static readonly object _lock = new object();

        public Task<bool> UserConnectedAsync(string userId, string connectionId)
        {
            var isOnlineFirstTime = false;

            lock (_lock)
            {
                if (!_onlineUsers.TryGetValue(userId, out var connections))
                {
                    connections = new HashSet<string>();
                    _onlineUsers[userId] = connections;
                }

                // nếu trước đó không có connection nào -> user vừa online
                if (connections.Count == 0)
                {
                    isOnlineFirstTime = true;
                }

                connections.Add(connectionId);
            }

            return Task.FromResult(isOnlineFirstTime);
        }

        public Task<bool> UserDisconnectedAsync(string userId, string connectionId)
        {
            var isOfflineNow = false;

            lock (_lock)
            {
                if (!_onlineUsers.TryGetValue(userId, out var connections))
                {
                    return Task.FromResult(false);
                }

                connections.Remove(connectionId);

                if (connections.Count == 0)
                {
                    _onlineUsers.TryRemove(userId, out _);
                    isOfflineNow = true;
                }
            }

            return Task.FromResult(isOfflineNow);
        }

        public Task<IReadOnlyList<string>> GetOnlineUsersAsync()
        {
            IReadOnlyList<string> users;

            lock (_lock)
            {
                users = _onlineUsers.Keys.ToList();
            }

            return Task.FromResult(users);
        }
    }
}
