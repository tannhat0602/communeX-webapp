using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CommuneX.Data;
using CommuneX.Models.Direct;

namespace CommuneX.Controllers
{
    [Authorize]
    public class DirectsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public DirectsController(ApplicationDbContext db) => _db = db;

        private static (string a, string b) NormalizePair(string u1, string u2)
            => (string.CompareOrdinal(u1, u2) < 0) ? (u1, u2) : (u2, u1);

        [HttpGet("/dm/open")]
        public async Task<IActionResult> Open(string userId)
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (me == null || string.IsNullOrWhiteSpace(userId) || userId == me)
                return RedirectToAction(nameof(Index));

            var (a, b) = NormalizePair(me, userId);

            var t = await _db.DirectThreads
                .FirstOrDefaultAsync(x => x.User1Id == a && x.User2Id == b);
            if (t == null)
            {
                t = new DirectThread { User1Id = a, User2Id = b, CreatedAt = DateTime.UtcNow };
                _db.DirectThreads.Add(t);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Thread), new { id = t.Id });
        }

        // Trang @me đơn giản: list thread của mình
        [HttpGet("/dm")]
        public async Task<IActionResult> Index()
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (me == null) return Challenge();

            var threads = await _db.DirectThreads
                .Include(t => t.User1).Include(t => t.User2)
                .Where(t => t.User1Id == me || t.User2Id == me)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            return View(threads);
        }

        [HttpGet("/dm/{id:int}")]
        public async Task<IActionResult> Thread(int id)
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (me == null) return Challenge();

            var t = await _db.DirectThreads
                .Include(x => x.User1).Include(x => x.User2)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (t == null) return NotFound();
            if (t.User1Id != me && t.User2Id != me) return Forbid();

            var messages = await _db.DirectMessages
                .Include(m => m.User)
                .Where(m => m.ThreadId == id)
                .OrderBy(m => m.Timestamp)
                .ToListAsync();

            ViewBag.Other =
                (t.User1Id == me) ? t.User2 : t.User1;

            // dựng DTO lịch sử giống page room
            var history = messages.Select(m => new
            {
                id = m.Id,
                authorId = m.UserId,
                userName = m.User?.UserName ?? m.User?.Email ?? "Ẩn danh",
                userEmail = m.User?.Email ?? "",
                avatarUrl = (string?)null,
                text = m.Content,
                iso = m.Timestamp.ToUniversalTime().ToString("o"),
                updatedIso = m.UpdatedAt.HasValue ? m.UpdatedAt.Value.ToUniversalTime().ToString("o") : null,
                isDeleted = m.IsDeleted
            }).ToList();

            ViewBag.HistoryJson = System.Text.Json.JsonSerializer.Serialize(history);

            return View();
        }
    }
}
