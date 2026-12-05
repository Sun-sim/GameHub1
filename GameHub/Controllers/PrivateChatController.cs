using GameHub.Data;
using GameHub.DTOs;
using GameHub.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;

namespace GameHub.Controllers;

[Authorize]
[ApiController]
[Route("api/private-chat")]
public class PrivateChatController : ControllerBase
{
    private readonly GameHubDbContext _context;

    private readonly IHubContext<PrivateChatHub> _hubContext;

    public PrivateChatController(
        GameHubDbContext context,
        IHubContext<PrivateChatHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    [HttpGet("conversations/{conversationId:int}/messages")]
    public async Task<IActionResult> GetMessages(
    int conversationId,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
    {
        // 1. 验证分页参数
        if (page <= 0 || pageSize <= 0 || pageSize > 100)
        {
            return BadRequest("分页参数错误");
        }

        // 2. 验证当前用户
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        // 3. 查询会话并验证访问权限
        var conversation = await _context.PrivateConversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.Id == conversationId &&
                (c.User1Id == userId || c.User2Id == userId));

        if (conversation == null)
        {
            return NotFound("私聊会话不存在");
        }

        // 4. 构建消息查询
        var query = _context.PrivateMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId);

        var totalCount = await query.CountAsync();

        // 5. 分页查询并映射DTO
        var messages = await query
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new PrivateMessageDto
            {
                Id = m.Id,
                ConversationId = m.ConversationId,
                SenderId = m.SenderId,
                ReceiverId = m.SenderId == conversation.User1Id
                    ? conversation.User2Id
                    : conversation.User1Id,
                Nickname = m.Sender.Nickname,
                Content = m.Content,
                SentAt = m.SentAt,
                IsRead = m.IsRead
            })
            .ToListAsync();

        return Ok(new PagedResult<PrivateMessageDto>(
            totalCount, page, pageSize, messages));
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        // 1. 验证当前用户
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        // 2. 查询当前用户的所有私聊会话
        var conversations = await _context.PrivateConversations
            .AsNoTracking()
            .Where(c =>
                c.User1Id == userId ||
                c.User2Id == userId)
            .Select(c => new PrivateConversationDto
            {
                Id = c.Id,

                OtherUserId = c.User1Id == userId
                    ? c.User2Id
                    : c.User1Id,

                OtherNickname = c.User1Id == userId
                    ? c.User2.Nickname
                    : c.User1.Nickname,

                LastMessage = c.Messages
                    .OrderByDescending(m => m.SentAt)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.Content)
                    .FirstOrDefault(),

                LastMessageAt = c.Messages
                    .Max(m => (DateTime?)m.SentAt),

                UnreadCount = c.Messages.Count(m =>
                    m.SenderId != userId &&
                    !m.IsRead)
            })
            .OrderByDescending(c => c.LastMessageAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        // 3. 返回会话列表
        return Ok(conversations);
    }


    //标记会话消息为已读
    [HttpPatch("conversations/{conversationId:int}/read")]
    public async Task<IActionResult> MarkAsRead(
    int conversationId,
    [FromQuery] int lastReadMessageId)
    {
        // 1. 验证当前用户
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        if (lastReadMessageId <= 0)
        {
            return BadRequest("消息ID无效");
        }

        // 2. 查询会话并验证权限
        var conversation = await _context.PrivateConversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.Id == conversationId &&
                (c.User1Id == userId || c.User2Id == userId));

        if (conversation == null)
        {
            return NotFound("私聊会话不存在");
        }

        // 3. 确定对方的用户ID
        int otherUserId = conversation.User1Id == userId
            ? conversation.User2Id
            : conversation.User1Id;

        // 4. 查询最后一条已查看的消息
        var lastMessage = await _context.PrivateMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(m =>
                m.Id == lastReadMessageId &&
                m.ConversationId == conversationId);

        if (lastMessage == null)
        {
            return NotFound("消息不存在");
        }

        // 5. 批量更新已读状态
        int updatedCount = await _context.PrivateMessages
            .Where(m =>
                m.ConversationId == conversationId &&
                m.SenderId == otherUserId &&
                !m.IsRead &&
                (m.SentAt < lastMessage.SentAt ||
                 (m.SentAt == lastMessage.SentAt &&
                  m.Id <= lastMessage.Id)))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.IsRead, true));

        // 6. 发送实时已读通知
        if (updatedCount > 0)
        {
            await _hubContext.Clients.Users(
                new[]
                {
                otherUserId.ToString(),
                userId.ToString()
                })
                .SendAsync("MessagesRead", new
                {
                    ConversationId = conversationId,
                    ReaderId = userId,
                    LastReadMessageId = lastMessage.Id,
                    LastReadMessageAt = lastMessage.SentAt
                });
        }

        return NoContent();
    }

    //--------------------------------------------------------------

    private async Task<(int UserId, IActionResult? Error)>
    ValidateCurrentUserAsync()
    {
        // 1. 从JWT声明中获取用户ID
        var claim = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(claim, out int userId))
        {
            return (0, Unauthorized("用户身份无效"));
        }

        // 2. 查询用户
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        // 3. 检查用户是否存在
        if (user == null)
        {
            return (0, Unauthorized("用户不存在"));
        }

        // 4. 检查账号状态
        if (user.IsDisabled)
        {
            return (0, StatusCode(403, "用户已被禁用"));
        }

        // 5. 验证成功
        return (userId, null);
    }
}