using System.Collections.Generic;
using CommuneX.Models.Chat;

namespace CommuneX.Models.Servers
{
    public class ServerBillingSummaryViewModel
    {
        public int ServerId { get; set; }
        public string ServerName { get; set; } = string.Empty;
        public bool IsOwner { get; set; }

        public ServerSubscription? ActiveSubscription { get; set; }

        public IReadOnlyList<ServerPlan> Plans { get; set; } = new List<ServerPlan>();
        public IReadOnlyList<ServerPayment> RecentPayments { get; set; } = new List<ServerPayment>();
    }
}
