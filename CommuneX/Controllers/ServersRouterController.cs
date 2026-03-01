using System.Linq;
using System.Threading.Tasks;
using CommuneX.Data;
using CommuneX.Models.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class ServersRouterController : Controller
{
    private readonly ApplicationDbContext _db;
    public ServersRouterController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Switch(int serverId)
    {
        var ch = await _db.Rooms.AsNoTracking()
            .Where(r => r.ServerId == serverId)
            .OrderBy(r => r.Type)    // ưu tiên Text
            .ThenBy(r => r.Name)
            .FirstOrDefaultAsync();

        if (ch == null) return RedirectToAction("Index", "Servers");
        return RedirectToAction("Join", "Chat", new { id = ch.Id });
    }
}
