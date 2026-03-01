using System;
using CommuneX.Models.Chat;

namespace CommuneX.Models.Servers
{
    public class ServerPaymentViewModel
    {
        public int ServerId { get; set; }
        public string ServerName { get; set; } = string.Empty;
        public bool IsOwner { get; set; }

        public int PaymentId { get; set; }

        public string PlanName { get; set; } = string.Empty;

        public decimal Amount { get; set; }
        public string Currency { get; set; } = "VND";

        public PaymentStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }

        public string? Provider { get; set; }
        public string? ProviderTransactionCode { get; set; }

        // Link PayOS
        public string? CheckoutUrl { get; set; }

        public DateTime SubscriptionStartedAt { get; set; }
        public DateTime? SubscriptionExpiresAt { get; set; }

        public bool IsPayOs =>
            string.Equals(Provider, "PayOS", StringComparison.OrdinalIgnoreCase);
    }
}
