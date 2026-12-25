using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Esraa.Api.Data;
using Esraa.Api.DTOs;
using Esraa.Api.Entities;
using Microsoft.AspNetCore.RateLimiting;

namespace Esraa.Api.Controllers;

// Nested route: a comment only makes sense inside its post => /api/posts/{postId}/comments
[ApiController]
[Produces("application/json")]
[Route("api/posts/{postId:int}/comments")]
public class CommentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public CommentsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/posts/{postId}/comments  (public, oldest first)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommentResponseDto>>> GetComments(int postId)
    {
        if (!await _context.Posts.AnyAsync(p => p.Id == postId))
        {
            return NotFound(new { message = $"المنشور رقم {postId} غير موجود." });
        }

        var comments = await _context.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentResponseDto
            {
                Id = c.Id,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                PostId = c.PostId,
                UserId = c.UserId,
                AuthorUsername = c.User.Username
            })
            .ToListAsync();

        return Ok(comments);
    }

    // GET: api/posts/{postId}/comments/{commentId}  (target of the Location header after POST)
    [HttpGet("{commentId:int}", Name = "GetCommentById")]
    public async Task<ActionResult<CommentResponseDto>> GetCommentById(int postId, int commentId)
    {
        var comment = await _context.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId && c.Id == commentId)
            .Select(c => new CommentResponseDto
            {
                Id = c.Id,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                PostId = c.PostId,
                UserId = c.UserId,
                AuthorUsername = c.User.Username
            })
            .FirstOrDefaultAsync();

        if (comment == null)
        {
            return NotFound(new { message = $"التعليق رقم {commentId} غير موجود على هذا المنشور." });
        }

        return Ok(comment);
    }

    // POST: api/posts/{postId}/comments  (protected)
    [Authorize]
    [HttpPost]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> CreateComment(int postId, [FromBody] CreateCommentRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int currentUserId))
        {
            return Unauthorized(new { message = "غير مصرح: تعذر التثبت من هوية المستخدم." });
        }

        // Quality check after trimming: reject empty / one-character noise and store the clean text
        var cleanContent = request.Content.Trim();

        if (cleanContent.Length < 2)
        {
            return BadRequest(new { message = "يجب أن يحتوي التعليق على حرفين على الأقل بعد إزالة المسافات." });
        }

        // Check the parent first: otherwise the database answers with "FOREIGN KEY constraint failed" (500)
        if (!await _context.Posts.AnyAsync(p => p.Id == postId))
        {
            return NotFound(new { message = $"المنشور رقم {postId} غير موجود." });
        }

        var author = await _context.Users.FindAsync(currentUserId);

        if (author == null)
        {
            return Unauthorized(new { message = "المستخدم صاحب الحساب غير موجود في النظام." });
        }

        var comment = new Comment
        {
            Content = cleanContent,
            PostId = postId,
            UserId = currentUserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        var response = new CommentResponseDto
        {
            Id = comment.Id,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            PostId = comment.PostId,
            UserId = comment.UserId,
            AuthorUsername = author.Username
        };

        return CreatedAtRoute("GetCommentById", new { postId, commentId = comment.Id }, response);
    }

    // DELETE: api/posts/{postId}/comments/{commentId}  (protected)
    [Authorize]
    [HttpDelete("{commentId:int}")]
    public async Task<IActionResult> DeleteComment(int postId, int commentId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int currentUserId))
        {
            return Unauthorized(new { message = "غير مصرح: تعذر التثبت من هوية المستخدم." });
        }

        // The comment must belong to the post in the URL.
        // Include(Post) is needed below to know who owns the post (one JOIN, no extra query)
        var comment = await _context.Comments
            .Include(c => c.Post)
            .FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId);

        if (comment == null)
        {
            return NotFound(new { message = $"التعليق رقم {commentId} غير موجود على هذا المنشور." });
        }

        // Dual authorization: the comment author may delete it (taking back their words),
        // and so may the owner of the post (moderating their own space).
        bool isCommentAuthor = comment.UserId == currentUserId;
        bool isPostOwner = comment.Post.UserId == currentUserId;

        if (!isCommentAuthor && !isPostOwner)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "ليس لديك صلاحية لحذف هذا التعليق. الحذف مقتصر على كاتب التعليق أو صاحب المنشور." });
        }

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
