using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CommuneX.Models.Chat
{
    public enum PaymentStatus
    {
        Pending = 0,
        Paid = 1,
        Failed = 2,
        Cancelled = 3
    }

    public class ServerPayment
    {
        public int Id { get; set; }

        [Required]
        public int SubscriptionId { get; set; }

        [ForeignKey(nameof(SubscriptionId))]
        public ServerSubscription? Subscription { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [MaxLength(8)]
        public string Currency { get; set; } = "VND";

        [Required]
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        // Provider thanh toán: PayOS, Manual, ...
        [MaxLength(32)]
        public string? Provider { get; set; }

        // Mã giao dịch / order code từ phía provider (nếu có)
        [MaxLength(128)]
        public string? ProviderTransactionCode { get; set; }

        // Link checkout PayOS để user bấm thanh toán
        [MaxLength(512)]
        public string? CheckoutUrl { get; set; }

        // OrderCode bên phía PayOS (ở đây mình dùng luôn Payment.Id)
        public long? ExternalOrderCode { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
    }
}
