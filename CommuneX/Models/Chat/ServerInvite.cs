using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CommuneX.Models.Chat
{
    public class ServerInvite
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(16)]
        public string Code { get; set; } = Guid.NewGuid().ToString("N")[..10]; // 10 ký tự

        [Required]
        public int ServerId { get; set; }
        [ForeignKey(nameof(ServerId))]
        public Server? Server { get; set; }

        [Required]
        public string CreatedById { get; set; } = default!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }   // null = không hết hạn
        public int? MaxUses { get; set; }          // null = không giới hạn
        public int UseCount { get; set; } = 0;
        public bool IsRevoked { get; set; } = false;
    }
}
