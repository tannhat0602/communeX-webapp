using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using CommuneX.Data;
using CommuneX.Models.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Collections.Concurrent;
using CommuneX.Services.Presence;
using System.Threading.Tasks;
using System;
using System.Text.RegularExpressions;
using CommuneX.Services.Notifications;
using CommuneX.Models.Notifications;
namespace CommuneX.Hubs;



[Authorize]
public class ChatHub : Hub
{
    private readonly IPresenceTracker _presenceTracker;

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _noti;

    // connectionId -> (roomId, displayName)
   
    private static readonly Regex _mentionRx =
    new Regex(@"@([\p{L}\p{N}_\.]{3,30})", RegexOptions.Compiled);

    private readonly IRoomParticipantTracker _roomTracker;


    public ChatHub(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IPresenceTracker presenceTracker,
    INotificationService noti,
    IRoomParticipantTracker roomTracker)
    {
        _context = context;
        _userManager = userManager;
        _presenceTracker = presenceTracker;
        _noti = noti;
        _roomTracker = roomTracker;
    }



    private async Task<string> GetDisplayNameAsync(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return "Ẩn danh";

        var u = await _userManager.Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new { x.DisplayName, x.UserName, x.Email })
            .FirstOrDefaultAsync();

        if (u == null) return "Ẩn danh";

        if (!string.IsNullOrWhiteSpace(u.DisplayName))
            return u.DisplayName;

        if (!string.IsNullOrWhiteSpace(u.UserName) && !u.UserName.Contains('@'))
            return u.UserName;

        if (!string.IsNullOrWhiteSpace(u.Email))
            return u.Email.Split('@')[0];

        return "Ẩn danh";
    }



    public async Task SendMessage(int roomId, string message, int? replyToId = null)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return;

        var displayName = await GetDisplayNameAsync(Context.User!);

        var msg = new Message
        {
            UserId = userId,
            RoomId = roomId,
            Content = message.Trim(),
            Timestamp = DateTime.UtcNow,
            IsDeleted = false,
            ReplyToId = replyToId,      // <<-- lưu quan hệ reply
            IsPinned = false            // mặc định
        };

        _context.Messages.Add(msg);
        await _context.SaveChangesAsync();

        string? replyName = null;
        string? replyText = null;

        if (replyToId.HasValue)
        {
            var parentMsg = await _context.Messages
                .Include(m => m.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == replyToId.Value);

            if (parentMsg != null)
            {
                replyName = parentMsg.User != null
                    ? (parentMsg.User.UserName ?? parentMsg.User.Email ?? "Ẩn danh")
                    : "Ẩn danh";

                replyText = parentMsg.Content;
            }
        }

        await Clients.Group(roomId.ToString()).SendAsync("ReceiveMessage", new
        {
            id = msg.Id,
            authorId = userId,

            displayName = displayName,   // tên đúng như SQL cột DisplayName
            userName = displayName,

            text = msg.Content,
            iso = msg.Timestamp.ToUniversalTime().ToString("o"),
            isDeleted = false,

            replyToId = replyToId,
            replyToName = replyName,
            replyToText = replyText,

            isPinned = msg.IsPinned
        });
        await NotifyMentionsAsync(roomId, msg.Id, msg.Content, userId, displayName);


    }


    public async Task JoinRoom(int roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomId.ToString());

        var userId = Context.UserIdentifier;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var displayName = await GetDisplayNameAsync(Context.User!);

        await _roomTracker.JoinTextRoomAsync(roomId, userId, displayName, Context.ConnectionId);

        var participants = await _roomTracker.GetTextParticipantsAsync(roomId);

        // đổi tên event nếu bạn muốn tách khỏi mention autocomplete
        await Clients.Group(roomId.ToString()).SendAsync("RoomParticipantsUpdated", roomId, participants);

        // Nếu bạn vẫn cần UpdateUserList (autocomplete) thì giữ thêm:
        // await Clients.Group(roomId.ToString()).SendAsync("UpdateUserList", participants.Select(x => x.DisplayName).ToList());
    }


    public async Task LeaveRoom(int roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId.ToString());

        var userId = Context.UserIdentifier;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        await _roomTracker.LeaveTextRoomAsync(roomId, userId, Context.ConnectionId);

        var participants = await _roomTracker.GetTextParticipantsAsync(roomId);
        await Clients.Group(roomId.ToString()).SendAsync("RoomParticipantsUpdated", roomId, participants);

        // Nếu giữ autocomplete:
        // await Clients.Group(roomId.ToString()).SendAsync("UpdateUserList", participants.Select(x => x.DisplayName).ToList());
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;

        if (!string.IsNullOrEmpty(userId))
        {
            // true nếu đây là connection đầu tiên của user này
            var isFirstConnection = await _presenceTracker.UserConnectedAsync(userId, Context.ConnectionId);

            // Gửi danh sách tất cả user đang online cho chính người vừa connect
            var onlineUsers = await _presenceTracker.GetOnlineUsersAsync();
            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);

            // Nếu user này vừa online (từ offline -> online) thì broadcast cho mọi người khác
            if (isFirstConnection)
            {
                await Clients.Others.SendAsync("UserIsOnline", userId);
            }
        }

        await base.OnConnectedAsync();

        // Nếu bạn có logic join room mặc định / gửi tin welcome thì để bên dưới
    }

    public override async Task OnDisconnectedAsync(Exception exception)
    {
        var userId = Context.UserIdentifier;

        if (!string.IsNullOrEmpty(userId))
        {
            // true nếu đây là connection cuối cùng, user vừa offline
            var isOffline = await _presenceTracker.UserDisconnectedAsync(userId, Context.ConnectionId);

            if (isOffline)
            {
                await Clients.Others.SendAsync("UserIsOffline", userId);
            }
        }

        // logic cũ của bạn (rời room, v.v.) nếu có
        await base.OnDisconnectedAsync(exception);
        var impacts = await _roomTracker.ConnectionClosedAsync(Context.ConnectionId);

        foreach (var impact in impacts)
        {
            if (impact.Scope == "text")
            {
                if (int.TryParse(impact.RoomKey, out var rid))
                {
                    var participants = await _roomTracker.GetTextParticipantsAsync(rid);
                    await Clients.Group(impact.RoomKey).SendAsync("RoomParticipantsUpdated", rid, participants);
                }
            }
        }

    }
    public async Task GetOnlineUsers()
    {
        var onlineUsers = await _presenceTracker.GetOnlineUsersAsync();
        await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
    }


    public async Task Typing(int roomId)
    {
        var name = await GetDisplayNameAsync(Context.User!);
        await Clients.OthersInGroup(roomId.ToString()).SendAsync("UserTyping", name);
    }

    public async Task StopTyping(int roomId)
    {
        var name = await GetDisplayNameAsync(Context.User!);
        await Clients.OthersInGroup(roomId.ToString()).SendAsync("UserStoppedTyping", name);
    }

    // ====== EDIT (chỉ tác giả) ======
    public async Task EditMessage(int messageId, string newContent)
    {
        if (string.IsNullOrWhiteSpace(newContent)) return;

        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier);
        var m = await _context.Messages.FirstOrDefaultAsync(x => x.Id == messageId);
        if (m == null || m.UserId != userId || m.IsDeleted) return;

        m.Content = newContent.Trim();
        m.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await Clients.Group(m.RoomId.ToString()).SendAsync("MessageEdited", new
        {
            id = m.Id,
            text = m.Content,
            updatedIso = m.UpdatedAt!.Value.ToUniversalTime().ToString("o")
        });
    }

    public async Task DeleteMessage(int messageId)
    {
        var userId = Context.User!.FindFirstValue(ClaimTypes.NameIdentifier);
        var m = await _context.Messages.FirstOrDefaultAsync(x => x.Id == messageId);
        if (m == null || m.UserId != userId || m.IsDeleted) return;

        m.IsDeleted = true;
        await _context.SaveChangesAsync();

        await Clients.Group(m.RoomId.ToString()).SendAsync("MessageDeleted", new { id = m.Id });
    }
    // Thêm đoạn này vào trong class ChatHub
    public async Task TogglePin(int messageId)
    {
        var msg = await _context.Messages.FindAsync(messageId);
        if (msg != null)
        {
            // 1. Đổi trạng thái
            msg.IsPinned = !msg.IsPinned;
            await _context.SaveChangesAsync();

            // 2. Báo cho tất cả mọi người trong phòng biết
            // Tên "MessagePinned" phải khớp với bên Javascript
            await Clients.Group(msg.RoomId.ToString()).SendAsync("MessagePinned", messageId, msg.IsPinned);
        }
    }


    private async Task NotifyMentionsAsync(int roomId, int messageId, string content, string actorUserId, string actorName)
    {
        var matches = _mentionRx.Matches(content);
        if (matches.Count == 0) return;

        // unique names
        var names = matches.Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // map DisplayName hoặc UserName
        var users = await _userManager.Users
            .Where(u =>
    (u.DisplayName != null && names.Contains(u.DisplayName)) ||
    (u.UserName != null && names.Contains(u.UserName))
)

            .Select(u => new { u.Id, u.DisplayName, u.UserName })
            .ToListAsync();

        foreach (var u in users)
        {
            if (u.Id == actorUserId) continue;

            await _noti.CreateAsync(new AppNotification
            {
                UserId = u.Id,
                ActorUserId = actorUserId,
                Type = NotificationType.MessageMention,
                Title = $"{actorName} đã nhắc đến bạn",
                Body = content.Length > 120 ? content.Substring(0, 120) + "…" : content,
                Url = $"/Chat/Join/{roomId}?mid={messageId}",

                RoomId = roomId,
                MessageId = messageId,
                GroupKey = $"mention:{roomId}:{messageId}"
            });
        }
    }
}