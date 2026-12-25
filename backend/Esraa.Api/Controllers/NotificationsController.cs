using System.Security.Claims;
using Esraa.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esraa.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(AppDbContext db) : ControllerBase
{
    int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Get(int page = 1, int pageSize = 20, bool unreadOnly = false)
    {
        pageSize = Math.Clamp(pageSize, 1, 50); page = Math.Max(page, 1);
        var q = db.Notifications.Where(n => n.UserId == Me);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var items = await q.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new { n.Id, n.Type, n.ActorId, ActorUsername = n.Actor.Username, n.PostId, n.IsRead, n.CreatedAt })
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> Unread() =>
        Ok(new { count = await db.Notifications.CountAsync(n => n.UserId == Me && !n.IsRead) });

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> Read(int id)
    {
        var me = Me;
        await db.Notifications.Where(n => n.Id == id && n.UserId == me)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll()
    {
        var me = Me;
        await db.Notifications.Where(n => n.UserId == me && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}
