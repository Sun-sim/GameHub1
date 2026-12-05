using GameHub.Data;
using GameHub.DTOs;
using GameHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GameHub.Hubs;

[Authorize]
public class PrivateChatHub : Hub
{
    private readonly GameHubDbContext _context;

    public PrivateChatHub(GameHubDbContext context)
    {
        _context = context;
    }

    public async Task SendPrivateMessage(
    int receiverId, string message)
    {
        // 1. 获取发送者身份
        if (!int.TryParse(Context.UserIdentifier, out int senderId))
        {
            throw new HubException("用户身份无效");
        }

        // 2. 检查消息内容
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new HubException("消息不能为空");
        }

        if (message.Length > 500)
        {
            throw new HubException("消息不能超过500个字符");
        }

        if (senderId == receiverId)
        {
            throw new HubException("不能给自己发送私聊消息");
        }

        // 3. 查询发送者
        var sender = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u =>
                u.Id == senderId && !u.IsDisabled);

        if (sender == null)
        {
            throw new HubException("发送者不存在或已被禁用");
        }

        // 4. 检查接收者
        bool receiverExists = await _context.Users
            .AnyAsync(u =>
                u.Id == receiverId && !u.IsDisabled);

        if (!receiverExists)
        {
            throw new HubException("接收者不存在或已被禁用");
        }

        // 5. 统一会话中的用户ID顺序
        int user1Id = Math.Min(senderId, receiverId);
        int user2Id = Math.Max(senderId, receiverId);

        // 6. 查询私聊会话
        var conversation = await _context.PrivateConversations
            .FirstOrDefaultAsync(c =>
                c.User1Id == user1Id &&
                c.User2Id == user2Id);

        // 7. 如果没有会话，则创建会话
        if (conversation == null)
        {
            conversation = new PrivateConversation
            {
                User1Id = user1Id,
                User2Id = user2Id,
                CreatedAt = DateTime.UtcNow
            };

            _context.PrivateConversations.Add(conversation);
        }

        // 8. 创建消息实体
        var privateMessage = new PrivateMessage
        {
            Conversation = conversation,
            SenderId = senderId,
            Content = message,
            SentAt = DateTime.UtcNow,
            IsRead = false
        };

        _context.PrivateMessages.Add(privateMessage);

        // 9. 保存到数据库
        await _context.SaveChangesAsync();

        // 10. 创建响应DTO
        var chatMessage = new PrivateMessageDto
        {
            Id = privateMessage.Id,
            ConversationId = privateMessage.ConversationId,
            SenderId = senderId,
            ReceiverId = receiverId,
            Nickname = sender.Nickname,
            Content = privateMessage.Content,
            SentAt = privateMessage.SentAt,
            IsRead = privateMessage.IsRead
        };
        // 11. 向接收者推送消息
        await Clients.User(receiverId.ToString())
            .SendAsync("ReceivePrivateMessage", chatMessage);

        // 12. 向发送者同步消息
        await Clients.User(senderId.ToString())
            .SendAsync("ReceivePrivateMessage", chatMessage);
    }
}