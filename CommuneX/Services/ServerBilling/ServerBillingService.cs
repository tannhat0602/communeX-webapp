using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models.Chat;
using Microsoft.EntityFrameworkCore;

namespace CommuneX.Services.ServerBilling
{
    public class ServerBillingService : IServerBillingService
    {
        private readonly ApplicationDbContext _db;

        public ServerBillingService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<ServerPlan>> GetAllPlansAsync()
        {
            return await _db.ServerPlans
                .OrderBy(p => p.MonthlyPrice)
                .ToListAsync();
        }

        public async Task<ServerSubscription?> GetActiveSubscriptionAsync(int serverId)
        {
            return await _db.ServerSubscriptions
                .Include(s => s.Plan)
                .Include(s => s.Owner)
                .Where(s => s.ServerId == serverId && s.IsActive)
                .OrderByDescending(s => s.StartedAt)
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<ServerPayment>> GetRecentPaymentsForServerAsync(int serverId, int take = 20)
        {
            return await _db.ServerPayments
                .Include(p => p.Subscription)
                    .ThenInclude(s => s.Plan)
                .Where(p => p.Subscription != null && p.Subscription.ServerId == serverId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(take)
                .ToListAsync();
        }

        public async Task<ServerPayment?> GetPaymentAsync(int paymentId)
        {
            return await _db.ServerPayments
                .Include(p => p.Subscription)
                    .ThenInclude(s => s.Plan)
                .Include(p => p.Subscription)
                    .ThenInclude(s => s.Server)
                .FirstOrDefaultAsync(p => p.Id == paymentId);
        }

        public async Task<(ServerSubscription subscription, ServerPayment? payment)> CreateSubscriptionAsync(
            int serverId,
            string ownerId,
            int planId,
            int months,
            string provider)
        {
            if (months <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(months), "Months must be greater than zero.");
            }

            var server = await _db.Servers.FindAsync(serverId);
            if (server == null)
            {
                throw new InvalidOperationException("Server not found.");
            }

            var plan = await _db.ServerPlans.FindAsync(planId);
            if (plan == null)
            {
                throw new InvalidOperationException("Plan not found.");
            }

            var now = DateTime.UtcNow;
            var expires = now.AddMonths(months);
            var totalPrice = plan.MonthlyPrice * months;

            var subscription = new ServerSubscription
            {
                ServerId = serverId,
                PlanId = planId,
                OwnerId = ownerId,
                StartedAt = now,
                ExpiresAt = expires,
                TotalPrice = totalPrice,
                IsActive = totalPrice <= 0
            };

            if (subscription.IsActive)
            {
                var oldActives = await _db.ServerSubscriptions
                    .Where(s => s.ServerId == serverId && s.IsActive)
                    .ToListAsync();

                foreach (var old in oldActives)
                {
                    old.IsActive = false;
                }
            }

            ServerPayment? payment = null;

            if (totalPrice > 0)
            {
                payment = new ServerPayment
                {
                    Subscription = subscription,
                    Amount = totalPrice,
                    Currency = "VND",
                    Status = PaymentStatus.Pending,
                    Provider = provider,
                    CreatedAt = now
                };

                _db.ServerPayments.Add(payment);
            }

            _db.ServerSubscriptions.Add(subscription);

            await _db.SaveChangesAsync();

            return (subscription, payment);
        }

        public async Task<bool> MarkPaymentAsPaidAsync(int paymentId, string? providerTransactionCode = null)
        {
            var payment = await _db.ServerPayments
                .Include(p => p.Subscription)
                .FirstOrDefaultAsync(p => p.Id == paymentId);

            if (payment == null)
            {
                return false;
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                return false;
            }

            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;
            payment.ProviderTransactionCode = providerTransactionCode;

            if (payment.Subscription != null)
            {
                var subscription = payment.Subscription;

                var otherSubs = await _db.ServerSubscriptions
                    .Where(s => s.ServerId == subscription.ServerId && s.IsActive && s.Id != subscription.Id)
                    .ToListAsync();

                foreach (var s in otherSubs)
                {
                    s.IsActive = false;
                }

                subscription.IsActive = true;
            }

            await _db.SaveChangesAsync();

            return true;
        }
    }
}
