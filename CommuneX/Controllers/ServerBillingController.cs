using System.Linq;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models.Chat;
using CommuneX.Models.Servers;
using CommuneX.Services.ServerBilling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CommuneX.Services.Payments;

namespace CommuneX.Controllers
{
    [Authorize]
    [Route("servers/{serverId:int}/billing")]
    public class ServerBillingController : Controller
    {
        private readonly IPayOsService _payOsService;

        private readonly ApplicationDbContext _db;
        private readonly IServerBillingService _billingService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ServerBillingController(
            ApplicationDbContext db,
            IServerBillingService billingService,
            UserManager<ApplicationUser> userManager,
            IPayOsService payOsService)
        {
            _db = db;
            _billingService = billingService;
            _userManager = userManager;
            _payOsService = payOsService;
        }

        // GET: /servers/{serverId}/billing
        [HttpGet("")]
        public async Task<IActionResult> Index(int serverId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Challenge();
            }

            var server = await _db.Servers
                .Include(s => s.Members)
                .FirstOrDefaultAsync(s => s.Id == serverId);

            if (server == null)
            {
                return NotFound();
            }

            var isOwner = server.OwnerId == userId;
            var isMember = server.Members.Any(m => m.UserId == userId);

            if (!isOwner && !isMember)
            {
                return Forbid();
            }

            var plans = await _billingService.GetAllPlansAsync();
            var activeSub = await _billingService.GetActiveSubscriptionAsync(serverId);
            var payments = await _billingService.GetRecentPaymentsForServerAsync(serverId, 10);

            var vm = new ServerBillingSummaryViewModel
            {
                ServerId = server.Id,
                ServerName = server.Name,
                IsOwner = isOwner,
                Plans = plans,
                ActiveSubscription = activeSub,
                RecentPayments = payments
            };

            return View(vm);
        }

        // POST: /servers/{serverId}/billing/create-subscription
        [HttpPost("create-subscription")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSubscription(int serverId, int planId, int months = 1)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Challenge();
            }

            var server = await _db.Servers.FirstOrDefaultAsync(s => s.Id == serverId);
            if (server == null)
            {
                return NotFound();
            }

            var isOwner = server.OwnerId == userId;
            if (!isOwner)
            {
                TempData["Error"] = "Chỉ chủ máy chủ mới được nâng cấp server.";
                return RedirectToAction(nameof(Index), new { serverId });
            }

            if (months <= 0)
            {
                months = 1;
            }

            var plan = await _db.ServerPlans.FirstOrDefaultAsync(p => p.Id == planId);
            if (plan == null)
            {
                TempData["Error"] = "Gói nâng cấp không tồn tại.";
                return RedirectToAction(nameof(Index), new { serverId });
            }

            // Tạo subscription + payment trong DB, provider = PayOS
            var result = await _billingService.CreateSubscriptionAsync(
                serverId,
                userId,
                planId,
                months,
                provider: "PayOS");

            var payment = result.payment;

            if (payment == null)
            {
                TempData["Success"] = "Đã áp dụng gói miễn phí cho máy chủ.";
                return RedirectToAction(nameof(Index), new { serverId });
            }

            // Tạo link thanh toán PayOS
            var amountInt = (int)payment.Amount;
            if (amountInt <= 0)
            {
                TempData["Error"] = "Số tiền thanh toán không hợp lệ.";
                return RedirectToAction(nameof(Index), new { serverId });
            }

            var description = $"Nâng cấp server {server.Name} - gói {plan.Name}";

            var returnUrl = Url.Action(
                action: nameof(Payment),
                controller: "ServerBilling",
                values: new { serverId, paymentId = payment.Id },
                protocol: Request.Scheme
            ) ?? string.Empty;

            var cancelUrl = Url.Action(
                action: nameof(Index),
                controller: "ServerBilling",
                values: new { serverId },
                protocol: Request.Scheme
            ) ?? string.Empty;

            var checkoutUrl = await _payOsService.CreatePaymentLinkAsync(
                orderCode: payment.Id,            // dùng luôn Id payment làm orderCode
                amount: amountInt,
                description: description,
                returnUrl: returnUrl,
                cancelUrl: cancelUrl);

            payment.CheckoutUrl = checkoutUrl;
            payment.ExternalOrderCode = payment.Id;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã tạo đơn nâng cấp. Vui lòng thanh toán qua PayOS.";
            return RedirectToAction(nameof(Payment), new { serverId, paymentId = payment.Id });
        }


        // GET: /servers/{serverId}/billing/payments/{paymentId}
        [HttpGet("payments/{paymentId:int}")]
        public async Task<IActionResult> Payment(int serverId, int paymentId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Challenge();
            }

            var payment = await _billingService.GetPaymentAsync(paymentId);
            if (payment == null || payment.Subscription == null || payment.Subscription.ServerId != serverId)
            {
                return NotFound();
            }

            var server = payment.Subscription.Server;
            if (server == null)
            {
                server = await _db.Servers.FirstOrDefaultAsync(s => s.Id == serverId);
                if (server == null)
                {
                    return NotFound();
                }
            }

            var isOwner = server.OwnerId == userId;
            var isMember = await _db.ServerMembers.AnyAsync(m => m.ServerId == serverId && m.UserId == userId);

            if (!isOwner && !isMember)
            {
                return Forbid();
            }

            var vm = new ServerPaymentViewModel
            {
                ServerId = server.Id,
                ServerName = server.Name,
                IsOwner = isOwner,
                PaymentId = payment.Id,
                PlanName = payment.Subscription.Plan != null ? payment.Subscription.Plan.Name : "Gói không rõ",
                Amount = payment.Amount,
                Currency = payment.Currency,
                Status = payment.Status,
                CreatedAt = payment.CreatedAt,
                PaidAt = payment.PaidAt,
                Provider = payment.Provider,
                ProviderTransactionCode = payment.ProviderTransactionCode,
                CheckoutUrl = payment.CheckoutUrl,
                SubscriptionStartedAt = payment.Subscription.StartedAt,
                SubscriptionExpiresAt = payment.Subscription.ExpiresAt
            };


            return View(vm);
        }

        // POST: /servers/{serverId}/billing/payments/{paymentId}/confirm
        [HttpPost("payments/{paymentId:int}/confirm")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int serverId, int paymentId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Challenge();
            }

            var payment = await _billingService.GetPaymentAsync(paymentId);
            if (payment == null || payment.Subscription == null || payment.Subscription.ServerId != serverId)
            {
                return NotFound();
            }

            var server = payment.Subscription.Server
                         ?? await _db.Servers.FirstOrDefaultAsync(s => s.Id == serverId);
            if (server == null)
            {
                return NotFound();
            }

            var isOwner = server.OwnerId == userId;
            if (!isOwner)
            {
                TempData["Error"] = "Chỉ chủ máy chủ mới được xác nhận thanh toán.";
                return RedirectToAction(nameof(Payment), new { serverId, paymentId });
            }

            if (payment.Status == PaymentStatus.Paid)
            {
                TempData["Success"] = "Đơn này đã được thanh toán trước đó.";
                return RedirectToAction(nameof(Index), new { serverId });
            }

            var success = await _billingService.MarkPaymentAsPaidAsync(paymentId, "TEST-" + paymentId);
            if (!success)
            {
                TempData["Error"] = "Không thể xác nhận thanh toán. Vui lòng thử lại.";
                return RedirectToAction(nameof(Payment), new { serverId, paymentId });
            }

            TempData["Success"] = "Thanh toán thành công và gói đã được kích hoạt.";
            return RedirectToAction(nameof(Index), new { serverId });
        }
    }
}
