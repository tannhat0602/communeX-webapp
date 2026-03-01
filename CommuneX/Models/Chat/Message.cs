using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommuneX.Models; // ApplicationUser của bạn nằm ở đây
using CommuneX.Data; // <-- bắt buộc

// Nếu ApplicationUser nằm ở namespace khác, sửa dòng trên cho đúng

namespace CommuneX.Models.Chat
{
    public class Message
    {
        [Key]
        public int Id { get; set; } // Khóa chính

        [Required(ErrorMessage = "Nội dung không được để trống")]
        public string Content { get; set; } = string.Empty; // Nội dung tin nhắn

        public DateTime Timestamp { get; set; } = DateTime.Now; // Thời gian gửi tin

        // === Người gửi ===
        [ForeignKey(nameof(User))]        // chỉ rõ FK chính xác để EF không tạo UserId1
        [StringLength(450)]               // khớp kiểu với Id của IdentityUser (nvarchar(450))
        public string? UserId { get; set; }

        public ApplicationUser? User { get; set; } // điều hướng tới người gửi

        // === Phòng chứa tin nhắn ===
        [ForeignKey(nameof(Room))]
        public int RoomId { get; set; }

        public Room? Room { get; set; }

        // === Trạng thái tin nhắn ===
        public bool IsDeleted { get; set; } = false;

        public DateTime? UpdatedAt { get; set; } // Lần cuối chỉnh sửa
        public bool IsPinned { get; set; }
        // === Trả lời một tin nhắn khác (self-reference) ===
        public int? ReplyToId { get; set; }

        [ForeignKey(nameof(ReplyToId))]
        public Message? ReplyTo { get; set; }

    }
}
