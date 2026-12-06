using Microsoft.Data.SqlClient;
using GameHub.Data;
using GameHub.DTOs;
using GameHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;

namespace GameHub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostsController : ControllerBase
{
    private readonly GameHubDbContext _context;

    public PostsController(GameHubDbContext context)
    {
        _context = context;
    }

    // 分页查询帖子
    [HttpGet]
    public async Task<IActionResult> GetPosts(
        [FromQuery] string? keyword = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page <= 0 || pageSize <= 0 || pageSize > 100 ||
            (long)(page - 1) * pageSize > int.MaxValue)
        {
            return BadRequest("分页参数错误");
        }

        var query = _context.Posts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(p =>
                p.Title.Contains(keyword) ||
                p.Content.Contains(keyword));
        }

        var totalCount = await query.CountAsync();

        var posts = await ProjectPosts(query)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedResult<PostResponseDto>(
            totalCount, page, pageSize, posts));
    }

    // 查询帖子详情
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPostById(int id)
    {
        var post = await ProjectPosts(
                _context.Posts.AsNoTracking())
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
        {
            return NotFound("帖子不存在");
        }

        return Ok(post);
    }

    // 发布帖子
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreatePost(SavePostDto dto)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var post = new Post
        {
            AuthorId = userId,
            Title = dto.Title,
            Content = dto.Content,
            CreatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);

        await _context.SaveChangesAsync();

        var response = await ProjectPosts(
                _context.Posts.AsNoTracking())
            .FirstAsync(p => p.Id == post.Id);

        return CreatedAtAction(
            nameof(GetPostById),
            new { id = post.Id },
            response);
    }

    // 编辑帖子
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdatePost(
        int id, SavePostDto dto)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (post, postError) =
            await GetOwnedPostAsync(id, userId);

        if (postError != null)
        {
            return postError;
        }

        post!.Title = dto.Title;
        post.Content = dto.Content;
        post.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var response = await ProjectPosts(
                _context.Posts.AsNoTracking())
            .FirstAsync(p => p.Id == id);

        return Ok(response);
    }

    // 删除帖子
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePost(int id)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (post, postError) =
            await GetOwnedPostAsync(id, userId);

        if (postError != null)
        {
            return postError;
        }

        _context.Posts.Remove(post!);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id:int}/comments")]
    public async Task<IActionResult> GetComments(
    int id,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
    {
        if (page <= 0 || pageSize <= 0 || pageSize > 100 ||
            (long)(page - 1) * pageSize > int.MaxValue)
        {
            return BadRequest("分页参数错误");
        }

        if (!await _context.Posts.AnyAsync(p => p.Id == id))
        {
            return NotFound("帖子不存在");
        }

        var query = _context.PostComments
            .AsNoTracking()
            .Where(c => c.PostId == id);

        var totalCount = await query.CountAsync();

        var comments = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new PostCommentResponseDto
            {
                Id = c.Id,
                PostId = c.PostId,
                UserId = c.UserId,
                Nickname = c.User.Nickname,
                Content = c.Content,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return Ok(new PagedResult<PostCommentResponseDto>(
            totalCount, page, pageSize, comments));
    }
    // 创建评论
    [Authorize]
    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> CreateComment(
    int id, CreateCommentDto dto)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        if (!await _context.Posts.AnyAsync(p => p.Id == id))
        {
            return NotFound("帖子不存在");
        }

        var comment = new PostComment
        {
            PostId = id,
            UserId = userId,
            Content = dto.Content,
            CreatedAt = DateTime.UtcNow
        };

        _context.PostComments.Add(comment);

        await _context.SaveChangesAsync();

        var response = await _context.PostComments
            .AsNoTracking()
            .Where(c => c.Id == comment.Id)
            .Select(c => new PostCommentResponseDto
            {
                Id = c.Id,
                PostId = c.PostId,
                UserId = c.UserId,
                Nickname = c.User.Nickname,
                Content = c.Content,
                CreatedAt = c.CreatedAt
            })
            .FirstAsync();

        return StatusCode(201, response);
    }
    // 删除评论
    [Authorize]
    [HttpDelete("{id:int}/comments/{commentId:int}")]
    public async Task<IActionResult> DeleteComment(
    int id, int commentId)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var comment = await _context.PostComments
            .FirstOrDefaultAsync(c =>
                c.Id == commentId &&
                c.PostId == id);

        if (comment == null)
        {
            return NotFound("评论不存在");
        }

        if (comment.UserId != userId)
        {
            return StatusCode(403, "无权删除此评论");
        }

        _context.PostComments.Remove(comment);

        await _context.SaveChangesAsync();

        return NoContent();
    }
    // 点赞帖子
    [Authorize]
    [HttpPut("{id:int}/like")]
    public async Task<IActionResult> LikePost(int id)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        if (!await _context.Posts.AnyAsync(p => p.Id == id))
        {
            return NotFound("帖子不存在");
        }

        bool exists = await _context.PostLikes
            .AnyAsync(l =>
                l.PostId == id &&
                l.UserId == userId);

        if (exists)
        {
            return NoContent();
        }

        var like = new PostLike
        {
            PostId = id,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.PostLikes.Add(like);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sqlEx &&
                  (sqlEx.Number == 2601 ||
                   sqlEx.Number == 2627))
        {
            // 并发请求导致重复点赞
            return NoContent();
        }

        return NoContent();
    }
    // 取消点赞
    [Authorize]
    [HttpDelete("{id:int}/like")]
    public async Task<IActionResult> UnlikePost(int id)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        if (!await _context.Posts.AnyAsync(p => p.Id == id))
        {
            return NotFound("帖子不存在");
        }

        await _context.PostLikes
            .Where(l =>
                l.PostId == id &&
                l.UserId == userId)
            .ExecuteDeleteAsync();

        return NoContent();
    }
    // 获取点赞状态
    [Authorize]
    [HttpGet("{id:int}/like")]
    public async Task<IActionResult> GetLikeStatus(int id)
    {
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        if (!await _context.Posts.AnyAsync(p => p.Id == id))
        {
            return NotFound("帖子不存在");
        }

        bool isLiked = await _context.PostLikes
            .AnyAsync(l =>
                l.PostId == id &&
                l.UserId == userId);

        return Ok(new { isLiked });
    }


    //----------------------------------------------------
    // 统一验证当前用户
    private async Task<(int UserId, IActionResult? Error)>
        ValidateCurrentUserAsync()
    {
        var claim = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(claim, out int userId))
        {
            return (0, Unauthorized("用户身份无效"));
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return (0, Unauthorized("用户不存在"));
        }

        if (user.IsDisabled)
        {
            return (0, StatusCode(403, "用户已被禁用"));
        }

        return (userId, null);
    }

    // 查询帖子并验证归属
    private async Task<(Post? Post, IActionResult? Error)>
        GetOwnedPostAsync(int id, int userId)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
        {
            return (null, NotFound("帖子不存在"));
        }

        if (post.AuthorId != userId)
        {
            return (null, StatusCode(403, "无权操作此帖子"));
        }

        return (post, null);
    }

    // 封装帖子DTO投影查询
    private static IQueryable<PostResponseDto> ProjectPosts(
        IQueryable<Post> query)
    {
        return query.Select(p => new PostResponseDto
        {
            Id = p.Id,
            AuthorId = p.AuthorId,
            AuthorNickname = p.Author.Nickname,
            Title = p.Title,
            Content = p.Content,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            CommentCount = p.Comments.Count(),
            LikeCount = p.Likes.Count()
        });
    }
}
