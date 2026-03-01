using CommuneX.Config;
using Microsoft.Extensions.Options;
using PayOS;
using PayOS.Models;
using PayOS.Models.V2.PaymentRequests;
using System;
using System.Threading.Tasks;

namespace CommuneX.Services.Payments
{
    public class PayOsService : IPayOsService
    {
        private readonly PayOsSettings _settings;
        private readonly PayOSClient _client;

        public PayOsService(IOptions<PayOsSettings> options)
        {
            _settings = options.Value;

            if (string.IsNullOrWhiteSpace(_settings.ClientId) ||
                string.IsNullOrWhiteSpace(_settings.ApiKey) ||
                string.IsNullOrWhiteSpace(_settings.ChecksumKey))
            {
                throw new InvalidOperationException(
                    "PayOS settings are not configured. Please check appsettings.json (section PayOs).");
            }

            _client = new PayOSClient(
                _settings.ClientId,
                _settings.ApiKey,
                _settings.ChecksumKey);
        }

        public async Task<string> CreatePaymentLinkAsync(
            long orderCode,
            int amount,
            string description,
            string returnUrl,
            string cancelUrl)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                description = "UpgradeServer";
            }

            // PayOS: mô tả tối đa 25 ký tự → cắt bớt
            const int maxDescriptionLength = 25;
            if (description.Length > maxDescriptionLength)
            {
                description = description.Substring(0, maxDescriptionLength);
            }

            var request = new CreatePaymentLinkRequest
            {
                OrderCode = orderCode,
                Amount = amount,
                Description = description,
                ReturnUrl = returnUrl,
                CancelUrl = cancelUrl
            };

            try
            {
                var paymentLink = await _client.PaymentRequests.CreateAsync(request);

                if (string.IsNullOrWhiteSpace(paymentLink.CheckoutUrl))
                {
                    throw new InvalidOperationException("payOS did not return a checkoutUrl.");
                }

                return paymentLink.CheckoutUrl;
            }
            catch (Exception ex)
            {
                // TODO: log ex nếu muốn
                throw new InvalidOperationException(
                    "Không thể tạo link thanh toán PayOS. Vui lòng kiểm tra cấu hình và thử lại.",
                    ex);
            }
        }

    }
}
