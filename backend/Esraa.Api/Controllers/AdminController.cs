using Esraa.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Esraa.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController(AppDbContext db) : ControllerBase
{
    [HttpPost("users/{id:int}/ban")]
    public Task<IActionResult> Ban(int id) => SetBan(id, true);

    [HttpDelete("users/{id:int}/ban")]
    public Task<IActionResult> Unban(int id) => SetBan(id, false);

    async Task<IActionResult> SetBan(int id, bool banned)
    {
        var u = await db.Users.FindAsync(id);
        if (u == null) return NotFound(new { message = $"المستخدم رقم {id} غير موجود." });
        if (u.Role == "Admin") return BadRequest(new { message = "لا يمكن حظر مدير." });
        u.IsBanned = banned;
        await db.SaveChangesAsync();
        return Ok(new { u.Id, u.Username, u.IsBanned });
    }

    [HttpDelete("posts/{id:int}")]
    public async Task<IActionResult> DeletePost(int id)
    {
        var p = await db.Posts.FindAsync(id);
        if (p == null) return NotFound(new { message = $"المنشور رقم {id} غير موجود." });
        db.Posts.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
