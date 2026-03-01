using System;
using System.Collections.Generic;

namespace CommuneX.Models.Chat
{
    public class Server
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Icon có thể null
        public string? IconUrl { get; set; }

        // Chủ sở hữu (ApplicationUser.Id)
        public string? OwnerId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ===== Navigations =====
        // Danh sách kênh (đã có trong DB)
        public ICollection<Room> Rooms { get; set; } = new List<Room>();

        // NEW: Thành viên server (ServerMember)
        public ICollection<ServerMember> Members { get; set; } = new List<ServerMember>();

        // NEW: Link mời (ServerInvite)
        public ICollection<ServerInvite> Invites { get; set; } = new List<ServerInvite>();

        public ICollection<ServerSubscription> Subscriptions { get; set; } = new List<ServerSubscription>();

    }
}
