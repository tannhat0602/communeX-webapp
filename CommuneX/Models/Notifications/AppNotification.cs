using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommuneX.Data;

namespace CommuneX.Models.Notifications
{
    public enum NotificationType
    {
        MessageMention = 1,
        DirectMessage = 2,
        FriendRequest = 3,
        FriendAccepted = 4,
        ServerInvite = 5,
        MessageReply = 6,
        System = 99
    }

    public class AppNotification
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public string UserId { get; set; } = default!;        // người nhận
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }

        public string? ActorUserId { get; set; }              // người gây ra (ai nhắn/ai mention…)
        public NotificationType Type { get; set; }

        [StringLength(120)]
        public string Title { get; set; } = default!;

        [StringLength(500)]
        public string? Body { get; set; }

        [StringLength(500)]
        public string? Url { get; set; }                      // link tới nơi cần mở (room/dm/…)

        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }

        // Optional: để chống spam nhiều noti cùng loại trong thời gian ngắn
        [StringLength(100)]
        public string? GroupKey { get; set; }

        // Optional: liên kết nội dung
        public int? RoomId { get; set; }
        public int? MessageId { get; set; }
        public int? ServerId { get; set; }
        public int? ThreadId { get; set; } // dm thread
    }
}
