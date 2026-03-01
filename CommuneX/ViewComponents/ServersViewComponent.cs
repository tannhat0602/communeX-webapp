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
    public class ServersViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public ServersViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db; _um = um;
        }

        public async Task<IViewComponentResult> InvokeAsync(int currentServerId = 0)
        {
            var userId = _um.GetUserId(HttpContext.User);
            if (string.IsNullOrEmpty(userId))
            {
                ViewBag.CurrentServerId = 0;
                ViewBag.DebugServersCount = -1; // không đăng nhập
                return View("Default", new List<Server>());
            }

            // Servers user là member
            var memberServers = await _db.ServerMembers
                .Where(m => m.UserId == userId)
                .Select(m => m.Server!)
                .AsNoTracking()
                .ToListAsync();

            // Nếu bạn là owner của server cũ nhưng chưa có membership → tự bổ sung (1 lần)
            if (memberServers.Count == 0)
            {
                var ownedMissing = await _db.Servers
                    .Where(s => s.OwnerId == userId)
                    .ToListAsync();

                if (ownedMissing.Count > 0)
                {
                    foreach (var s in ownedMissing)
                        _db.ServerMembers.Add(new ServerMember { ServerId = s.Id, UserId = userId, Role = ServerRole.Owner });
                    await _db.SaveChangesAsync();

                    memberServers.AddRange(ownedMissing);
                }
            }

            var servers = memberServers
                .Select(s => new Server { Id = s.Id, Name = s.Name, IconUrl = s.IconUrl })
                .OrderBy(s => s.Name)
                .ToList();

            ViewBag.CurrentServerId = currentServerId;
            ViewBag.DebugServersCount = servers.Count; // DEBUG: số server mà VC render
            return View("Default", servers);
        }
    }
}
