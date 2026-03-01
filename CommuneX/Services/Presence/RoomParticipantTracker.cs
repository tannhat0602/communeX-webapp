using System.Collections.Concurrent;

namespace CommuneX.Services.Presence;

public sealed class RoomParticipantTracker : IRoomParticipantTracker
{
    private readonly ConcurrentDictionary<string, RoomState> _rooms = new();
    private readonly ConcurrentDictionary<string, ConnectionIndex> _connections = new();

    public Task JoinTextRoomAsync(int roomId, string userId, string displayName, string connectionId)
        => JoinAsync("text", roomId.ToString(), userId, displayName, connectionId);

    public Task LeaveTextRoomAsync(int roomId, string userId, string connectionId)
        => LeaveAsync("text", roomId.ToString(), userId, connectionId);

    public Task JoinVoiceRoomAsync(string roomId, string userId, string displayName, string connectionId)
        => JoinAsync("voice", roomId, userId, displayName, connectionId);

    public Task LeaveVoiceRoomAsync(string roomId, string userId, string connectionId)
        => LeaveAsync("voice", roomId, userId, connectionId);

    public Task<IReadOnlyList<RoomParticipantDto>> GetTextParticipantsAsync(int roomId)
        => GetParticipantsAsync("text", roomId.ToString());

    public Task<IReadOnlyList<RoomParticipantDto>> GetVoiceParticipantsAsync(string roomId)
        => GetParticipantsAsync("voice", roomId);

    public Task<IReadOnlyList<RoomImpact>> ConnectionClosedAsync(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var idx))
        {
            return Task.FromResult<IReadOnlyList<RoomImpact>>(Array.Empty<RoomImpact>());
        }

        var key = MakeKey(idx.Scope, idx.RoomKey);
        if (!_rooms.TryGetValue(key, out var room))
        {
            return Task.FromResult<IReadOnlyList<RoomImpact>>(Array.Empty<RoomImpact>());
        }

        lock (room.Sync)
        {
            if (room.Users.TryGetValue(idx.UserId, out var u))
            {
                u.ConnectionIds.Remove(connectionId);
                if (u.ConnectionIds.Count == 0)
                {
                    room.Users.Remove(idx.UserId);
                }
            }

            if (room.Users.Count == 0)
            {
                _rooms.TryRemove(key, out _);
            }
        }

        return Task.FromResult<IReadOnlyList<RoomImpact>>(new[] { new RoomImpact(idx.Scope, idx.RoomKey) });
    }

    private Task JoinAsync(string scope, string roomKey, string userId, string displayName, string connectionId)
    {
        var key = MakeKey(scope, roomKey);
        var room = _rooms.GetOrAdd(key, _ => new RoomState());

        lock (room.Sync)
        {
            if (!room.Users.TryGetValue(userId, out var u))
            {
                u = new UserState(displayName);
                room.Users[userId] = u;
            }

            u.DisplayName = displayName;
            u.ConnectionIds.Add(connectionId);
        }

        _connections[connectionId] = new ConnectionIndex(scope, roomKey, userId);
        return Task.CompletedTask;
    }

    private Task LeaveAsync(string scope, string roomKey, string userId, string connectionId)
    {
        var key = MakeKey(scope, roomKey);

        if (_rooms.TryGetValue(key, out var room))
        {
            lock (room.Sync)
            {
                if (room.Users.TryGetValue(userId, out var u))
                {
                    u.ConnectionIds.Remove(connectionId);
                    if (u.ConnectionIds.Count == 0)
                    {
                        room.Users.Remove(userId);
                    }
                }

                if (room.Users.Count == 0)
                {
                    _rooms.TryRemove(key, out _);
                }
            }
        }

        _connections.TryRemove(connectionId, out _);
        return Task.CompletedTask;
    }

    private Task<IReadOnlyList<RoomParticipantDto>> GetParticipantsAsync(string scope, string roomKey)
    {
        var key = MakeKey(scope, roomKey);
        if (!_rooms.TryGetValue(key, out var room))
        {
            return Task.FromResult<IReadOnlyList<RoomParticipantDto>>(Array.Empty<RoomParticipantDto>());
        }

        lock (room.Sync)
        {
            var list = room.Users
                .Select(x => new RoomParticipantDto(x.Key, x.Value.DisplayName))
                .OrderBy(x => x.DisplayName)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<IReadOnlyList<RoomParticipantDto>>(list);
        }
    }

    private static string MakeKey(string scope, string roomKey) => scope + "|" + roomKey;

    private sealed class RoomState
    {
        public object Sync { get; } = new();
        public Dictionary<string, UserState> Users { get; } = new();
    }

    private sealed class UserState
    {
        public UserState(string displayName) { DisplayName = displayName; }
        public string DisplayName { get; set; }
        public HashSet<string> ConnectionIds { get; } = new();
    }

    private sealed record ConnectionIndex(string Scope, string RoomKey, string UserId);
}
