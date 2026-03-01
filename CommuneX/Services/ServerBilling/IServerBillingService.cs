using System.Collections.Generic;
using System.Threading.Tasks;
using CommuneX.Models.Chat;

namespace CommuneX.Services.ServerBilling
{
    public interface IServerBillingService
    {
        Task<IReadOnlyList<ServerPlan>> GetAllPlansAsync();

        Task<ServerSubscription?> GetActiveSubscriptionAsync(int serverId);

        Task<IReadOnlyList<ServerPayment>> GetRecentPaymentsForServerAsync(int serverId, int take = 20);

        /// <summary>
        /// Lấy chi tiết một payment theo Id (kèm Subscription, Plan, Server).
        /// </summary>
        Task<ServerPayment?> GetPaymentAsync(int paymentId);

        /// <summary>
        /// Tạo subscription mới cho server, kèm 1 payment (nếu gói có giá > 0).
        /// Nếu gói miễn phí (giá = 0) sẽ active luôn và không tạo payment.
        /// </summary>
        Task<(ServerSubscription subscription, ServerPayment? payment)> CreateSubscriptionAsync(
            int serverId,
            string ownerId,
            int planId,
            int months,
            string provider);

        /// <summary>
        /// Đánh dấu 1 payment là đã thanh toán, đồng thời active subscription tương ứng.
        /// </summary>
        Task<bool> MarkPaymentAsPaidAsync(int paymentId, string? providerTransactionCode = null);
    }
}
