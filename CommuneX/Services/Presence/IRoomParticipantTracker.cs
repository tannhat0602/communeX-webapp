namespace CommuneX.Services.Presence;

public interface IRoomParticipantTracker
{
    Task JoinTextRoomAsync(int roomId, string userId, string displayName, string connectionId);
    Task LeaveTextRoomAsync(int roomId, string userId, string connectionId);

    Task JoinVoiceRoomAsync(string roomId, string userId, string displayName, string connectionId);
    Task LeaveVoiceRoomAsync(string roomId, string userId, string connectionId);

    // trả về danh sách room bị ảnh hưởng khi disconnect để hub broadcast lại đúng chỗ
    Task<IReadOnlyList<RoomImpact>> ConnectionClosedAsync(string connectionId);

    Task<IReadOnlyList<RoomParticipantDto>> GetTextParticipantsAsync(int roomId);
    Task<IReadOnlyList<RoomParticipantDto>> GetVoiceParticipantsAsync(string roomId);
}

public sealed record RoomImpact(string Scope, string RoomKey);
