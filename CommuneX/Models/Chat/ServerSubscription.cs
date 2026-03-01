using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommuneX.Data;

namespace CommuneX.Models.Chat
{
    public class ServerSubscription
    {
        public int Id { get; set; }

        [Required]
        public int ServerId { get; set; }

        [ForeignKey(nameof(ServerId))]
        public Server? Server { get; set; }

        [Required]
        public int PlanId { get; set; }

        [ForeignKey(nameof(PlanId))]
        public ServerPlan? Plan { get; set; }

        // Ai là người trả tiền nâng cấp (thường là Owner server)
        [Required]
        public string OwnerId { get; set; } = string.Empty;

        [ForeignKey(nameof(OwnerId))]
        public ApplicationUser? Owner { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }

        // Đánh dấu subscription này đang active cho server
        public bool IsActive { get; set; } = true;

        // Tổng tiền cho đơn nâng cấp này (vd: 3 tháng * giá 1 tháng)
        public decimal TotalPrice { get; set; }

        // Lịch sử thanh toán thuộc subscription này
        public ICollection<ServerPayment> Payments { get; set; } = new List<ServerPayment>();
    }
}
