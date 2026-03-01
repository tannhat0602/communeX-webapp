using System;
using System.Collections.Generic; // Cần thêm dòng này cho List<>
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CommuneX.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChatController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ======= Trang danh sách phòng (cũ) =======
        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .AsNoTracking()
                .OrderBy(r => r.SortOrder) // Sắp xếp theo thứ tự tùy chỉnh
                .ThenBy(r => r.Name)       // Sau đó mới đến tên
                .ToListAsync();

            ViewBag.AllRooms = rooms;
            ViewBag.CurrentRoomId = 0;
            return View(rooms);
        }

        // Tạo phòng kiểu cũ (form MVC)
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Room room)
        {
            ModelState.Remove("OwnerId");
            ModelState.Remove("Owner");

            if (ModelState.IsValid)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                room.OwnerId = userId;

                // Mặc định đưa xuống cuối danh sách (tùy chọn)
                var maxSort = await _context.Rooms.MaxAsync(r => (int?)r.SortOrder) ?? 0;
                room.SortOrder = maxSort + 1;

                _context.Add(room);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            return View(room);
        }

        // ======= Join 1 room (kênh) =======
        public async Task<IActionResult> Join(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.Server)
                .Include(r => r.Messages)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
                return NotFound();

            room.Messages = room.Messages
                .OrderBy(m => m.Timestamp)
                .Take(500)
                .ToList();

            ViewBag.CurrentServerId = room.ServerId;
            ViewBag.CurrentRoomId = room.Id;

            return View(room);
        }

        // ======= API tạo kênh text/voice cho sidebar (JS fetch) =======
        [HttpPost]
        public async Task<IActionResult> CreateChannel([FromBody] CreateChannelRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("Tên kênh không được để trống.");

            var server = await _context.Servers
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.ServerId);

            if (server == null)
                return NotFound("Server không tồn tại.");

            ChannelType channelType;
            if (!Enum.TryParse(request.Type, true, out channelType))
                channelType = ChannelType.Text;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Tìm SortOrder lớn nhất hiện tại trong Server này để thêm vào cuối
            var maxSort = await _context.Rooms
                .Where(r => r.ServerId == request.ServerId && r.Type == channelType)
                .MaxAsync(r => (int?)r.SortOrder) ?? 0;

            var room = new Room
            {
                Name = request.Name.Trim(),
                ServerId = request.ServerId,
                Type = channelType,
                OwnerId = userId,
                SortOrder = maxSort + 1
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            return Json(new
            {
                id = room.Id,
                name = room.Name,
                type = room.Type.ToString(),
                serverId = room.ServerId
            });
        }

        // ======= API Cập nhật thứ tự kênh (Kéo thả) =======
        [HttpPost]
        public async Task<IActionResult> ReorderChannels([FromBody] ChannelReorderRequest req)
        {
            if (req.ChannelIds == null || !req.ChannelIds.Any()) return Ok();

            // Lấy danh sách các phòng cần update
            var roomsToUpdate = await _context.Rooms
                .Where(r => req.ChannelIds.Contains(r.Id))
                .ToListAsync();

            // Duyệt qua danh sách ID gửi lên (đã sắp xếp đúng thứ tự)
            for (int i = 0; i < req.ChannelIds.Count; i++)
            {
                var id = req.ChannelIds[i];
                var room = roomsToUpdate.FirstOrDefault(r => r.Id == id);
                if (room != null)
                {
                    room.SortOrder = i; // Gán vị trí mới (0, 1, 2...)
                }
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        // DTOs
        public class CreateChannelRequest
        {
            public int ServerId { get; set; }
            public string Name { get; set; }
            public string Type { get; set; }
        }

        public class ChannelReorderRequest
        {
            public int ServerId { get; set; }
            public List<int> ChannelIds { get; set; }
        }
    }
}