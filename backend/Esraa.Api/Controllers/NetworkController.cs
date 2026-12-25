using System.Security.Claims;
using Esraa.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esraa.Api.Controllers;

[ApiController]
[Route("api/users")]
public class NetworkController(AppDbContext db) : ControllerBase
{
    static (int skip, int take) Pg(int page, int size) { size = Math.Clamp(size, 1, 50); return ((Math.Max(page, 1) - 1) * size, size); }

    [HttpGet("{id:int}/followers")]
    public async Task<IActionResult> Followers(int id, int page = 1, int pageSize = 20)
    {
        var (skip, take) = Pg(page, pageSize);
        return Ok(await db.Follows.Where(f => f.FollowingId == id).OrderByDescending(f => f.CreatedAt)
            .Skip(skip).Take(take)
            .Select(f => new { f.Follower.Id, f.Follower.Username, f.Follower.Bio, Since = f.CreatedAt }).ToListAsync());
    }

    [HttpGet("{id:int}/following")]
    public async Task<IActionResult> Following(int id, int page = 1, int pageSize = 20)
    {
        var (skip, take) = Pg(page, pageSize);
        return Ok(await db.Follows.Where(f => f.FollowerId == id).OrderByDescending(f => f.CreatedAt)
            .Skip(skip).Take(take)
            .Select(f => new { f.Following.Id, f.Following.Username, f.Following.Bio, Since = f.CreatedAt }).ToListAsync());
    }

    // Users you don't follow yet, most followed first
    [Authorize]
    [HttpGet("suggestions")]
    public async Task<IActionResult> Suggestions(int take = 10)
    {
        var me = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await db.Users
            .Where(u => u.Id != me && !u.IsBanned && !u.Followers.Any(f => f.FollowerId == me))
            .OrderByDescending(u => u.Followers.Count).Take(Math.Clamp(take, 1, 30))
            .Select(u => new { u.Id, u.Username, u.Bio, Followers = u.Followers.Count }).ToListAsync());
    }
}
