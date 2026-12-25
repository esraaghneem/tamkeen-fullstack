using Esraa.Api.DTOs;
using Esraa.Api.DTOs.Common;
using Esraa.Api.Entities;

namespace Esraa.Api.Services;

// Database calls are asynchronous, so every method now returns a Task
public interface IPostService
{
    Task<PagedResult<PostResponseDto>> GetAllPostsAsync(
        PaginationParams paging, int? currentUserId = null, CancellationToken cancellationToken = default);
    Task<PostResponseDto?> GetPostByIdAsync(int id, int? currentUserId = null);
    Task<Post> CreatePostAsync(Post newPost);
    Task<IEnumerable<PostResponseDto>> GetPostsByUserAsync(int userId, int? currentUserId = null);
    Task<PagedResult<FeedPostResponseDto>> GetFeedAsync(
        PaginationParams paging, int? currentUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<FeedPostResponseDto>> GetFollowingFeedAsync(
        PaginationParams paging, int currentUserId, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync();
    Task<IEnumerable<PostResponseDto>> SearchPostsAsync(string term, int? currentUserId = null);
}
