using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CommuneX.Data;
using CommuneX.Models.Chat;

namespace CommuneX.Controllers
{
    [Authorize]
    public class InvitesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public InvitesController(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db; _um = um;
        }

        // POST /Invites/Create?serverId=123&maxUses=10&expiresMinutes=60
        [HttpPost]
        public async Task<IActionResult> Create(int serverId, int? maxUses, int? expiresMinutes)
        {
            var me = await _um.GetUserAsync(User);

            // Chỉ Owner mới được tạo invite
            var isOwner = await _db.ServerMembers
                .AnyAsync(m => m.ServerId == serverId && m.UserId == me!.Id && m.Role == ServerRole.Owner);
            if (!isOwner) return Forbid();

            var invite = new ServerInvite
            {
                ServerId = serverId,
                CreatedById = me!.Id,
                MaxUses = maxUses,
                ExpiresAt = expiresMinutes.HasValue ? DateTime.UtcNow.AddMinutes(expiresMinutes.Value) : (DateTime?)null
            };

            _db.ServerInvites.Add(invite);
            await _db.SaveChangesAsync();

            // Trả URL kiểu /Invites/Join?code=... (đã hỗ trợ cả 2 dạng)
            var url = Url.Action("Join", "Invites", new { code = invite.Code }, Request.Scheme)!;
            return Json(new { code = invite.Code, url });
        }

        // Hỗ trợ: /invite/{code}
        [AllowAnonymous]
        [HttpGet("/invite/{code}")]
        public Task<IActionResult> JoinByPath(string code) => HandleJoin(code);

        // Hỗ trợ: /Invites/Join?code=...
        [AllowAnonymous]
        [HttpGet]
        public Task<IActionResult> Join(string code) => HandleJoin(code);

        // Core join logic
        private async Task<IActionResult> HandleJoin(string code)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null)
            {
                var returnUrl = Url.Action("Join", "Invites", new { code });
                return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl });
            }

            var invite = await _db.ServerInvites.FirstOrDefaultAsync(i => i.Code == code);
            if (invite == null || invite.IsRevoked)
            {
                TempData["JoinMsg"] = "❌ Invite không hợp lệ hoặc đã bị thu hồi.";
                return RedirectToAction("Index", "Servers");
            }
            if (invite.ExpiresAt.HasValue && invite.ExpiresAt < DateTime.UtcNow)
            {
                TempData["JoinMsg"] = "⏰ Invite đã hết hạn.";
                return RedirectToAction("Index", "Servers");
            }
            if (invite.MaxUses.HasValue && invite.UseCount >= invite.MaxUses.Value)
            {
                TempData["JoinMsg"] = "🚫 Invite đã đạt giới hạn lượt dùng.";
                return RedirectToAction("Index", "Servers");
            }

            var exists = await _db.ServerMembers
                .AnyAsync(m => m.ServerId == invite.ServerId && m.UserId == me.Id);
            if (!exists)
            {
                _db.ServerMembers.Add(new ServerMember
                {
                    ServerId = invite.ServerId,
                    UserId = me.Id,
                    Role = ServerRole.Member
                });
            }

            invite.UseCount++;
            await _db.SaveChangesAsync();

            TempData["JoinMsg"] = "✅ Bạn đã tham gia máy chủ thành công!";
            return RedirectToAction("Index", "Servers");
        }
    }
}
