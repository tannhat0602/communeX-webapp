using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CommuneX.Models.Chat
{
    public class ServerPlan
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(64)]
        public string Name { get; set; } = string.Empty;

        // Mã nội bộ, ví dụ: "FREE", "BOOST1"
        [MaxLength(32)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(256)]
        public string? Description { get; set; }

        // Giá theo tháng (VND)
        public decimal MonthlyPrice { get; set; }

        // Một vài giới hạn để mô phỏng "boost" giống Discord
        public int MaxMembers { get; set; }
        public int MaxTextChannels { get; set; }
        public int MaxVoiceChannels { get; set; }
        public int MaxUploadSizeMb { get; set; }

        // Subscription gắn với gói này
        public ICollection<ServerSubscription> Subscriptions { get; set; } = new List<ServerSubscription>();
    }
}
