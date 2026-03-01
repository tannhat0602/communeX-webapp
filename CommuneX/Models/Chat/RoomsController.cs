using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CommuneX.Data;
using CommuneX.Models.Chat;

namespace CommuneX.Controllers
{
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public RoomsController(ApplicationDbContext db)
        {
            _db = db;
        }

        public class CreateRoomDto
        {
            public int ServerId { get; set; }
            public string Name { get; set; } = string.Empty;
            public ChannelType Type { get; set; }  // 0 = Text, 1 = Voice
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromBody] CreateRoomDto dto)
        {
            if (dto.ServerId <= 0)
                return BadRequest("ServerId không hợp lệ.");

            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Tên kênh không được rỗng.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Unauthorized();

            // Kiểm tra user có là member của server không
            var isMember = await _db.ServerMembers
                .AnyAsync(m => m.ServerId == dto.ServerId && m.UserId == userId);

            if (!isMember)
                return Forbid();

            var room = new Room
            {
                Name = dto.Name.Trim(),
                ServerId = dto.ServerId,
                Type = dto.Type,
                OwnerId = userId
            };

            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();

            // JS ở Channels/Default.cshtml đang expect { id: ... }
            return Ok(new { id = room.Id });
        }
    }
}
