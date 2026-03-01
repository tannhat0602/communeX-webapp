using System.Threading.Tasks;

namespace CommuneX.Services.Payments
{
    public interface IPayOsService
    {
        /// <summary>
        /// Tạo link thanh toán trên PayOS và trả về checkoutUrl.
        /// orderCode: mã đơn hàng (mình sẽ dùng chính Id của ServerPayment sau này).
        /// amount: số tiền (VND).
        /// </summary>
        Task<string> CreatePaymentLinkAsync(
            long orderCode,
            int amount,
            string description,
            string returnUrl,
            string cancelUrl);
    }
}
