using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

using CommuneX.Data;
using CommuneX.Models.Chat;

namespace CommuneX.ViewComponents
{
    public class ChannelsViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public ChannelsViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db; _um = um;
        }

        public async Task<IViewComponentResult> InvokeAsync(int serverId, int currentChannelId = 0)
        {
            var userId = _um.GetUserId(HttpContext.User);

            // user phải là member
            var isMember = await _db.ServerMembers.AnyAsync(m => m.ServerId == serverId && m.UserId == userId);
            if (!isMember)
            {
                ViewBag.CurrentChannelId = 0;
                ViewBag.ServerId = serverId;
                ViewBag.CanInvite = false;
                return View("Default", new List<Room>());
            }

            // list channels
            var chans = await _db.Rooms
                .AsNoTracking()
                .Where(r => r.ServerId == serverId)
                .OrderBy(r => r.Type).ThenBy(r => r.Name)
                .ToListAsync();

            // Owner mới được tạo invite (bạn có thể nới cho Moderator nếu muốn)
            var canInvite = await _db.ServerMembers
                .AnyAsync(m => m.ServerId == serverId && m.UserId == userId && m.Role == ServerRole.Owner);

            ViewBag.CurrentChannelId = currentChannelId;
            ViewBag.ServerId = serverId;
            ViewBag.CanInvite = canInvite;

            return View("Default", chans);
        }
    }
}
