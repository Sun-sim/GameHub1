using GameHub.Data;
using GameHub.Services;
using GameHub.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;

namespace GameHub.Hubs;

[Authorize]
public class TeamChatHub : Hub
{
    private readonly GameHubDbContext _context;
    private readonly ConnectionManager _connectionManager;

    public TeamChatHub(
        GameHubDbContext context,
        ConnectionManager connectionManager)
    {
        _context = context;
        _connectionManager = connectionManager;
    }

    // 建立连接
    public override async Task OnConnectedAsync()
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            Context.Abort();
            return;
        }

        var teamId = await GetCurrentTeamIdAsync(userId.Value);

        if (teamId == null)
        {
            Context.Abort();
            return;
        }

        // 记录用户与连接的对应关系
        _connectionManager.Add(
            userId.Value,
            Context.ConnectionId);

        try
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                $"team-{teamId}");

            await base.OnConnectedAsync();
        }
        catch
        {
            _connectionManager.Remove(Context.ConnectionId);
            throw;
        }
    }

    // 断开连接
    public override async Task OnDisconnectedAsync(
        Exception? exception)
    {
        // 删除连接记录
        _connectionManager.Remove(Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }

    // 发送队伍消息
    public async Task SendMessage(string message)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            throw new HubException("用户身份无效");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new HubException("消息不能为空");
        }

        if (message.Length > 500)
        {
            throw new HubException("消息不能超过500个字符");
        }

        var member = await _context.TeamMembers
            .AsNoTracking()
            .Where(tm => tm.UserId == userId.Value
                && !tm.User.IsDisabled)
            .Select(tm => new
            {
                tm.TeamId,
                tm.User.Nickname
            })
            .FirstOrDefaultAsync();

        if (member == null)
        {
            throw new HubException("您当前不在队伍中");
        }

        var chatMessage = new ChatMessageDto
        {
            TeamId = member.TeamId,
            SenderId = userId.Value,
            Nickname = member.Nickname,
            Content = message,
            SentAt = DateTime.UtcNow
        };

        await Clients.Group($"team-{member.TeamId}")
            .SendAsync("ReceiveMessage", chatMessage);
    }

    // 获取当前用户 Id
    private int? GetCurrentUserId()
    {
        var value = Context.User?
            .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(value, out int userId))
        {
            return null;
        }

        return userId;
    }

    // 查询当前用户所在队伍
    private async Task<int?> GetCurrentTeamIdAsync(int userId)
    {
        return await _context.TeamMembers
            .Where(tm => tm.UserId == userId
                && !tm.User.IsDisabled)
            .Select(tm => (int?)tm.TeamId)
            .FirstOrDefaultAsync();
    }
}