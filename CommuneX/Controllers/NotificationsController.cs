using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CommuneX.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CommuneX.Controllers
{
    [Authorize]
    [Route("notifications")]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public NotificationsController(ApplicationDbContext db) => _db = db;

        private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet("recent")]
        public async Task<IActionResult> Recent(int take = 20)
        {
            if (UserId == null) return Unauthorized();

            var data = await _db.Notifications
                .Where(x => x.UserId == UserId)
                .OrderByDescending(x => x.CreatedAt)
                .Take(Math.Clamp(take, 1, 50))
                .Select(x => new {
                    id = x.Id,
                    type = (int)x.Type,
                    title = x.Title,
                    body = x.Body,
                    url = x.Url,
                    createdAtIso = x.CreatedAt.ToString("o"),
                    isRead = x.IsRead
                })
                .ToListAsync();

            return Json(data);
        }

        [HttpPost("read/{id:long}")]
        public async Task<IActionResult> MarkRead(long id)
        {
            if (UserId == null) return Unauthorized();

            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
            if (n == null) return NotFound();

            if (!n.IsRead)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            return Ok();
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            if (UserId == null) return Unauthorized();

            var q = await _db.Notifications
                .Where(x => x.UserId == UserId && !x.IsRead)
                .ToListAsync();

            foreach (var n in q)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> UnreadCount()
        {
            if (UserId == null) return Unauthorized();

            var c = await _db.Notifications.CountAsync(x => x.UserId == UserId && !x.IsRead);
            return Json(new { count = c });
        }
    }
}
