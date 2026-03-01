using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models;
using CommuneX.Models.Friends;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CommuneX.Controllers
{
    [Authorize]
    [Route("friends")]
    public class FriendsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public FriendsController(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db;
            _um = um;
        }

        // Cặp (a,b) có thứ tự ổn định để so sánh/ghi Friendship
        private static (string u1, string u2) NormalizePair(string a, string b)
            => string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);

        // GET /friends
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Challenge();

            var vm = new FriendsIndexViewModel();

            // Danh sách bạn bè
            var friends = await _db.Friendships
                .Include(f => f.User1).Include(f => f.User2)
                .Where(f => f.User1Id == me.Id || f.User2Id == me.Id)
                .ToListAsync();

            foreach (var f in friends)
            {
                var other = f.User1Id == me.Id ? f.User2 : f.User1;
                vm.Friends.Add(new FriendSummary
                {
                    UserId = other.Id,
                    DisplayName = other.DisplayName,
                    UserName = other.UserName,
                    IsOnline = other.LastActiveAt >= DateTime.UtcNow.AddMinutes(-2)

                });
            }

            // Lời mời đến
            var incoming = await _db.FriendRequests
                .Include(r => r.FromUser)
                .Where(r => r.ToUserId == me.Id && r.Status == FriendRequestStatus.Pending)
                .ToListAsync();

            vm.IncomingRequests.AddRange(incoming.Select(r => new FriendRequestSummary
            {
                Id = r.Id,
                FromUserId = r.FromUserId,
                FromDisplayName = r.FromUser.DisplayName,
                FromUserName = r.FromUser.UserName
            }));

            // Lời mời mình gửi đi (nếu bạn muốn hiển thị ở UI)
            var outgoing = await _db.FriendRequests
                .Include(r => r.ToUser)
                .Where(r => r.FromUserId == me.Id && r.Status == FriendRequestStatus.Pending)
                .ToListAsync();

            vm.OutgoingRequests.AddRange(outgoing.Select(r => new FriendRequestSummary
            {
                Id = r.Id,
                FromUserId = r.ToUserId,                // người bên kia
                FromDisplayName = r.ToUser.DisplayName, // tên hiển thị của người nhận
                FromUserName = r.ToUser.UserName
            }));

            // Để layout biết đang ở @me (serverId=0)
            ViewBag.CurrentServerId = 0;

            return View(vm);
        }

        // GET /friends/add  (trang “Thêm bạn” có ô input + JS)
        [HttpGet("add")]
        public IActionResult Add() => View();

        // GET /friends/search?term=abc  — trả JSON
        [HttpGet("search")]
        [Produces("application/json")]
        public async Task<IActionResult> Search(string term)
        {
            var meId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            term = (term ?? "").Trim();
            if (term.Length == 0) return Json(Array.Empty<object>());

            // Dùng LIKE để match 1 phần username + display name + email
            var users = await _db.Users
                .Where(u => u.Id != meId &&
                            (EF.Functions.Like(u.UserName, $"%{term}%") ||
                             (u.DisplayName != null && EF.Functions.Like(u.DisplayName, $"%{term}%")) ||
                             (u.Email != null && EF.Functions.Like(u.Email, $"%{term}%"))))
                .OrderBy(u => u.UserName)
                .Take(20)
                .Select(u => new {
                    id = u.Id,
                    userName = u.UserName!,
                    displayName = u.DisplayName ?? u.UserName!
                })
                .ToListAsync();

            return new JsonResult(users);
        }

        public class FriendStatusResponse
        {
            public string Status { get; set; } = "none"; // self, friends, outgoing, incoming, none
        }

        // GET /friends/status?userId=...
        [HttpGet("status")]
        [Produces("application/json")]
        public async Task<IActionResult> Status(string userId)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            if (string.IsNullOrWhiteSpace(userId) || userId == me.Id)
                return Ok(new FriendStatusResponse { Status = "self" });

            var target = await _um.FindByIdAsync(userId);
            if (target == null)
                return Ok(new FriendStatusResponse { Status = "none" });

            var pair = NormalizePair(me.Id, target.Id);

            var isFriend = await _db.Friendships.AnyAsync(f => f.User1Id == pair.u1 && f.User2Id == pair.u2);
            if (isFriend) return Ok(new FriendStatusResponse { Status = "friends" });

            var outgoing = await _db.FriendRequests.FirstOrDefaultAsync(r =>
                r.FromUserId == me.Id && r.ToUserId == target.Id && r.Status == FriendRequestStatus.Pending);
            if (outgoing != null) return Ok(new FriendStatusResponse { Status = "outgoing" });

            var incoming = await _db.FriendRequests.FirstOrDefaultAsync(r =>
                r.FromUserId == target.Id && r.ToUserId == me.Id && r.Status == FriendRequestStatus.Pending);
            if (incoming != null) return Ok(new FriendStatusResponse { Status = "incoming" });

            return Ok(new FriendStatusResponse { Status = "none" });
        }

        // POST /friends/send   — AJAX body { targetUserId }
        public class AddFriendRequestDto { public string TargetUserId { get; set; } = string.Empty; }

        [HttpPost("send")]
        public async Task<IActionResult> Send([FromBody] AddFriendRequestDto dto)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var targetId = dto?.TargetUserId?.Trim();
            if (string.IsNullOrWhiteSpace(targetId) || targetId == me.Id)
                return BadRequest("Người dùng không hợp lệ.");

            var target = await _um.FindByIdAsync(targetId);
            if (target == null) return NotFound("Không tìm thấy người dùng.");

            var pair = NormalizePair(me.Id, target.Id);

            // Đã là bạn bè?
            var alreadyFriend = await _db.Friendships.AnyAsync(f => f.User1Id == pair.u1 && f.User2Id == pair.u2);
            if (alreadyFriend) return BadRequest("Hai bạn đã là bạn bè.");

            // Mình đã gửi trước?
            var existingOutgoing = await _db.FriendRequests.FirstOrDefaultAsync(r =>
                r.FromUserId == me.Id && r.ToUserId == target.Id && r.Status == FriendRequestStatus.Pending);
            if (existingOutgoing != null) return BadRequest("Bạn đã gửi lời mời kết bạn trước đó.");

            // Bên kia đã gửi -> auto accept
            var existingIncoming = await _db.FriendRequests.FirstOrDefaultAsync(r =>
                r.FromUserId == target.Id && r.ToUserId == me.Id && r.Status == FriendRequestStatus.Pending);

            if (existingIncoming != null)
            {
                existingIncoming.Status = FriendRequestStatus.Accepted;
                existingIncoming.RespondedAt = DateTime.UtcNow;

                _db.Friendships.Add(new Friendship
                {
                    User1Id = pair.u1,
                    User2Id = pair.u2,
                    CreatedAt = DateTime.UtcNow
                });

                await _db.SaveChangesAsync();
                return Ok(new { autoAccepted = true });
            }

            // Tạo request mới
            _db.FriendRequests.Add(new FriendRequest
            {
                FromUserId = me.Id,
                ToUserId = target.Id,
                Status = FriendRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            return Ok(new { sent = true });
        }

        // POST /friends/accept
        [HttpPost("accept")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Challenge();

            var req = await _db.FriendRequests
                .FirstOrDefaultAsync(r => r.Id == id && r.ToUserId == me.Id);
            if (req == null) return NotFound();
            if (req.Status != FriendRequestStatus.Pending)
                return RedirectToAction(nameof(Index));

            var pair = NormalizePair(req.FromUserId, req.ToUserId);

            req.Status = FriendRequestStatus.Accepted;
            req.RespondedAt = DateTime.UtcNow;

            _db.Friendships.Add(new Friendship
            {
                User1Id = pair.u1,
                User2Id = pair.u2,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST /friends/decline
        [HttpPost("decline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Challenge();

            var req = await _db.FriendRequests
                .FirstOrDefaultAsync(r => r.Id == id && r.ToUserId == me.Id);
            if (req == null) return NotFound();

            if (req.Status == FriendRequestStatus.Pending)
            {
                req.Status = FriendRequestStatus.Declined;
                req.RespondedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
