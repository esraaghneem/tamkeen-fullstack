using System.Security.Claims;
using Esraa.Api.Data;
using Esraa.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esraa.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class BookmarksController(AppDbContext db) : ControllerBase
{
    int Me => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("posts/{id:int}/bookmark")]
    public async Task<IActionResult> Add(int id)
    {
        var me = Me;
        if (!await db.Posts.AnyAsync(p => p.Id == id))
            return NotFound(new { message = $"المنشور رقم {id} غير موجود." });
        if (!await db.Bookmarks.AnyAsync(b => b.UserId == me && b.PostId == id))
        {
            db.Bookmarks.Add(new Bookmark { UserId = me, PostId = id });
            try { await db.SaveChangesAsync(); } catch (DbUpdateException) { /* double click: already saved */ }
        }
        return NoContent();
    }

    [HttpDelete("posts/{id:int}/bookmark")]
    public async Task<IActionResult> Remove(int id)
    {
        var me = Me;
        await db.Bookmarks.Where(b => b.UserId == me && b.PostId == id).ExecuteDeleteAsync();
        return NoContent();
    }

    [HttpGet("bookmarks")]
    public async Task<IActionResult> List(int page = 1, int pageSize = 10)
    {
        var me = Me; pageSize = Math.Clamp(pageSize, 1, 50); page = Math.Max(page, 1);
        var items = await db.Bookmarks.Where(b => b.UserId == me)
            .OrderByDescending(b => b.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new { b.PostId, b.Post.Content, b.Post.UserId, Username = b.Post.User.Username, b.Post.CreatedAt, SavedAt = b.CreatedAt })
            .ToListAsync();
        return Ok(items);
    }
}
