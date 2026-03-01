using System.Collections.Generic;

namespace CommuneX.Models.Friends
{
    public class FriendSummary
    {
        public string UserId { get; set; } = default!;
        public string? DisplayName { get; set; }
        public string? UserName { get; set; }
        public bool IsOnline { get; set; }
    }

    public class FriendRequestSummary
    {
        public int Id { get; set; }
        public string FromUserId { get; set; } = default!;
        public string? FromDisplayName { get; set; }
        public string? FromUserName { get; set; }
    }

    public class FriendsIndexViewModel
    {
        public List<FriendSummary> Friends { get; set; } = new();
        public List<FriendRequestSummary> IncomingRequests { get; set; } = new();
        public List<FriendRequestSummary> OutgoingRequests { get; set; } = new();
    }
}
