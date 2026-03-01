using CommuneX.Data;
using CommuneX.Models.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace CommuneX.Controllers
{
    [Authorize]
    public class ServersController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ServersController(ApplicationDbContext db) => _db = db;

        // Liệt kê server mà user là thành viên
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var servers = await _db.ServerMembers
                .Where(m => m.UserId == userId)
                .Select(m => m.Server!)
                .OrderBy(s => s.Name)
                .AsNoTracking()
                .ToListAsync();

            return View(servers);
        }

        [HttpGet]
        public IActionResult Create() => View();

        // Tạo server riêng tư + seed kênh + add owner vào members
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError("Name", "Tên máy chủ không được rỗng.");
                return View();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();

            var server = new Server
            {
                Name = name.Trim(),
                OwnerId = userId
            };
            _db.Servers.Add(server);
            await _db.SaveChangesAsync();

            // seed kênh
            var text = new Room { Name = "general", ServerId = server.Id, Type = ChannelType.Text, OwnerId = userId };
            var voice = new Room { Name = "Voice 1", ServerId = server.Id, Type = ChannelType.Voice, OwnerId = userId };
            _db.Rooms.AddRange(text, voice);

            // add owner vào members
            _db.ServerMembers.Add(new ServerMember
            {
                ServerId = server.Id,
                UserId = userId,
                Role = ServerRole.Owner
            });

            await _db.SaveChangesAsync();

            return RedirectToAction("Join", "Chat", new { id = text.Id });
        }

        // (tuỳ chọn) chi tiết server: chỉ thành viên mới xem được
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();

            var isMember = await _db.ServerMembers.AnyAsync(m => m.ServerId == id && m.UserId == userId);
            if (!isMember) return Forbid();

            var server = await _db.Servers
                .Include(s => s.Rooms)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (server == null) return NotFound();
            return View(server);
        }
        [Authorize]
        [HttpGet("/debug/membership/{serverId}")]
        public async Task<IActionResult> CheckMember(int serverId)
        {
            var userId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!;
            var isMember = await _db.ServerMembers.AnyAsync(m => m.ServerId == serverId && m.UserId == userId);
            return Content(isMember ? "Member=YES" : "Member=NO");
        }
        [Authorize]
        [HttpGet("/debug/myservers")]
        public async Task<IActionResult> MyServers([FromServices] ApplicationDbContext db, [FromServices] UserManager<ApplicationUser> um)
        {
            var userId = um.GetUserId(User);
            var servers = await db.ServerMembers
                .Where(m => m.UserId == userId)
                .Select(m => new { m.ServerId, m.Server!.Name })
                .OrderBy(x => x.Name)
                .ToListAsync();

            return Json(servers);
        }

    }
}
