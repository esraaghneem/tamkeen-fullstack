using System.Text.RegularExpressions;
using Esraa.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esraa.Api.Controllers;

// Hashtags are read straight from the post text (#word), so no extra table or migration is needed
[ApiController]
[Route("api/tags")]
public class TagsController(AppDbContext db) : ControllerBase
{
    static readonly Regex Tag = new(@"#([\p{L}\p{N}_]+)", RegexOptions.Compiled);

    [HttpGet("trending")]
    public async Task<IActionResult> Trending(int days = 7, int take = 10)
    {
        var since = DateTime.UtcNow.AddDays(-Math.Clamp(days, 1, 30));
        var texts = await db.Posts.Where(p => p.CreatedAt >= since)
            .OrderByDescending(p => p.CreatedAt).Take(2000).Select(p => p.Content).ToListAsync();
        var top = texts
            .SelectMany(t => Tag.Matches(t).Select(m => m.Groups[1].Value.ToLower()).Distinct())
            .GroupBy(x => x)
            .Select(g => new { tag = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count).Take(Math.Clamp(take, 1, 50));
        return Ok(top);
    }

    [HttpGet("{tag}/posts")]
    public async Task<IActionResult> Posts(string tag, int page = 1, int pageSize = 10)
    {
        tag = tag.TrimStart('#').ToLower();
        page = Math.Max(page, 1); pageSize = Math.Clamp(pageSize, 1, 50);
        var rows = await db.Posts.Where(p => EF.Functions.Like(p.Content, "%#" + tag + "%"))
            .OrderByDescending(p => p.CreatedAt).Take(500)
            .Select(p => new { p.Id, p.Content, p.CreatedAt, p.UserId, Username = p.User.Username, Likes = p.Likes.Count })
            .ToListAsync();
        var exact = rows.Where(r => Tag.Matches(r.Content).Any(m => m.Groups[1].Value.ToLower() == tag)).ToList();
        return Ok(new { page, pageSize, total = exact.Count, items = exact.Skip((page - 1) * pageSize).Take(pageSize) });
    }
}
