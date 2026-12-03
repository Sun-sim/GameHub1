using GameHub.Data;
using GameHub.DTOs;
using GameHub.Hubs;
using GameHub.Models;
using GameHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;

namespace GameHub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeamsController : ControllerBase
{
    private readonly GameHubDbContext _context;
    private readonly IHubContext<TeamChatHub> _hubContext;
    private readonly ConnectionManager _connectionManager;

    public TeamsController(
        GameHubDbContext context,
        IHubContext<TeamChatHub> hubContext,
        ConnectionManager connectionManager)
    {
        _context = context;
        _hubContext = hubContext;
        _connectionManager = connectionManager;
    }

    [HttpGet]
    public async Task<IActionResult> GetTeams(
        [FromQuery] string? game = null,
        [FromQuery] string? keyword = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page <= 0 || pageSize > 100 || pageSize <= 0)
        {
            return BadRequest("页码或页面大小错误");
        }

        var query = _context.Teams
            .AsNoTracking()
            .Where(t => !t.IsClosed);

        if (!string.IsNullOrWhiteSpace(game))
        {
            query = query.Where(t => t.Game == game);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(t =>
                t.Title.Contains(keyword) ||
                t.Description.Contains(keyword));
        }

        var totalCount = await query.CountAsync();

        var teams = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                Team = t,
                MemberCount = t.Members.Count()
            })
            .ToListAsync();

        return Ok(new PagedResult<TeamResponseDto>(
            totalCount,
            page,
            pageSize,
            teams.Select(t =>
                ToResponseDto(t.Team, t.MemberCount)).ToList()));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTeamById(int id)
    {
        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound();
        }

        return Ok(await ToResponseDtoAsync(team));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateTeam(CreateTeamDto dto)
    {
        var userId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(userId, out int creatorId))
        {
            return Unauthorized("用户身份无效");
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == creatorId);

        if (user == null)
        {
            return Unauthorized("用户不存在");
        }

        if (user.IsDisabled)
        {
            return StatusCode(403, "用户已被禁用，无法创建队伍");
        }

        if (await IsUserInTeamAsync(creatorId))
        {
            return Conflict("您已经处于一个队伍中，无法创建新队伍");
        }

        var team = new Team
        {
            Title = dto.Title,
            Game = dto.Game,
            Description = dto.Description,
            MaxPlayers = dto.MaxPlayers,
            CreatedAt = DateTime.UtcNow,
            IsClosed = false,
            CreatorId = creatorId
        };

        // 创建者自动成为队伍成员
        team.Members.Add(new TeamMember
        {
            UserId = creatorId,
            JoinedAt = DateTime.UtcNow
        });

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTeamById),
            new { id = team.Id },
            ToResponseDto(team, 1));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTeam(
        int id, UpdateTeamDto dto)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        team!.Title = dto.Title;
        team.Game = dto.Game;
        team.Description = dto.Description;

        await _context.SaveChangesAsync();

        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return Ok(await ToResponseDtoAsync(team));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        // 新增：提前获取所有成员的用户 Id
        var memberIds = await _context.TeamMembers
            .Where(tm => tm.TeamId == id)
            .Select(tm => tm.UserId)
            .ToListAsync();

        _context.Teams.Remove(team!);
        await _context.SaveChangesAsync();

        // 新增：将所有成员移出通信分组
        foreach (var memberId in memberIds)
        {
            await RemoveUserFromGroupAsync(memberId, id);
        }

        return NoContent();
    }

    [Authorize]
    [HttpPatch("{id:int}/close")]
    public async Task<IActionResult> CloseTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        if (team!.IsClosed)
        {
            return Conflict("该招募已经关闭");
        }

        team.IsClosed = true;
        await _context.SaveChangesAsync();

        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return Ok(await ToResponseDtoAsync(team));
    }

    [Authorize]
    [HttpPatch("{id:int}/reopen")]
    public async Task<IActionResult> ReopenTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        if (!team!.IsClosed)
        {
            return Conflict("该招募已经开启");
        }

        team.IsClosed = false;
        await _context.SaveChangesAsync();

        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return Ok(await ToResponseDtoAsync(team));
    }

    [Authorize]
    [HttpPost("{id:int}/join")]
    public async Task<IActionResult> JoinTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var team = await _context.Teams
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.IsClosed,
                t.MaxPlayers,
                MemberCount = t.Members.Count()
            })
            .FirstOrDefaultAsync();

        if (team == null)
        {
            return NotFound("队伍不存在");
        }

        if (await IsUserInTeamAsync(userId))
        {
            return Conflict("您已经处于一个队伍中");
        }

        if (team.IsClosed)
        {
            return Conflict("该招募已经关闭");
        }

        if (team.MemberCount >= team.MaxPlayers)
        {
            return Conflict("队伍人数已满");
        }

        _context.TeamMembers.Add(new TeamMember
        {
            TeamId = id,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        });
        

        await _context.SaveChangesAsync();

        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return NoContent();
    }

    [Authorize]
    [HttpDelete("{id:int}/leave")]
    public async Task<IActionResult> LeaveTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound("队伍不存在");
        }

        if (team.CreatorId == userId)
        {
            return Conflict("队长不能退出队伍，请先解散队伍");
        }

        var teamMember = await _context.TeamMembers
            .FirstOrDefaultAsync(tm =>
                tm.TeamId == id && tm.UserId == userId);

        if (teamMember == null)
        {
            return NotFound("您未加入该队伍");
        }

        _context.TeamMembers.Remove(teamMember);
        await _context.SaveChangesAsync();

        // 新增：将当前用户移出通信分组
        await RemoveUserFromGroupAsync(userId, id);

        // 新增：通知剩余成员
        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return NoContent();
    }

    [HttpGet("{id:int}/members")]
    public async Task<IActionResult> GetTeamMembers(int id)
    {
        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound("队伍不存在");
        }

        var result = await _context.TeamMembers
            .AsNoTracking()
            .Where(tm => tm.TeamId == id)
            .Select(tm => new TeamMemberResponseDto
            {
                UserId = tm.UserId,
                Username = tm.User.Username,
                Nickname = tm.User.Nickname,
                JoinedAt = tm.JoinedAt,
                IsOwner = tm.UserId == team.CreatorId
            })
            .OrderByDescending(tm => tm.IsOwner)
            .ThenBy(tm => tm.JoinedAt)
            .ToListAsync();

        return Ok(result);
    }

    [Authorize]
    [HttpGet("my-team")]
    public async Task<IActionResult> GetMyTeam()
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.Members.Any(m => m.UserId == userId));

        if (team == null)
        {
            return NotFound("您当前未加入队伍");
        }

        return Ok(await ToResponseDtoAsync(team));
    }

    [Authorize]
    [HttpDelete("{id:int}/members/{memberId:int}")]
    public async Task<IActionResult> KickMember(
    int id, int memberId)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        if (memberId == userId)
        {
            return Conflict("队长不能踢出自己");
        }

        var member = await _context.TeamMembers
            .FirstOrDefaultAsync(tm =>
                tm.TeamId == id && tm.UserId == memberId);

        if (member == null)
        {
            return NotFound("该用户不在队伍中");
        }

        _context.TeamMembers.Remove(member);
        await _context.SaveChangesAsync();

        // 新增：将被踢出的用户移出通信分组
        await RemoveUserFromGroupAsync(memberId, id);

        // 新增：通知剩余成员
        await _hubContext.Clients.Group($"team-{id}")
            .SendAsync("TeamChanged");

        return NoContent();
    }

    // ==================== 辅助方法 ====================

    // 验证当前登录用户
    private async Task<(int UserId, IActionResult? Error)>
        ValidateCurrentUserAsync()
    {
        var userId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(userId, out int id))
        {
            return (0, Unauthorized("用户身份无效"));
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return (0, Unauthorized("用户不存在"));
        }

        if (user.IsDisabled)
        {
            return (0, StatusCode(403, "用户已被禁用"));
        }

        return (id, null);
    }

    // 查询队伍并验证队长权限
    private async Task<(Team? Team, IActionResult? Error)>
        GetOwnedTeamAsync(int id, int userId)
    {
        var team = await _context.Teams
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return (null, NotFound("招募信息不存在"));
        }

        if (team.CreatorId != userId)
        {
            return (null, StatusCode(403, "您没有权限操作此队伍"));
        }

        return (team, null);
    }

    // 将 Team 实体转换为响应 DTO
    private static TeamResponseDto ToResponseDto(
        Team team, int memberCount)
    {
        return new TeamResponseDto
        {
            Id = team.Id,
            Title = team.Title,
            Game = team.Game,
            Description = team.Description,
            MaxPlayers = team.MaxPlayers,
            CreatedAt = team.CreatedAt,
            IsClosed = team.IsClosed,
            CreatorId = team.CreatorId,
            MemberCount = memberCount
        };
    }

    // 查询当前成员人数并转换为响应 DTO
    private async Task<TeamResponseDto> ToResponseDtoAsync(Team team)
    {
        var memberCount = await _context.TeamMembers
            .CountAsync(tm => tm.TeamId == team.Id);

        return ToResponseDto(team, memberCount);
    }

    // 判断用户是否已经处于某个队伍中
    private async Task<bool> IsUserInTeamAsync(int userId)
    {
        return await _context.TeamMembers
            .AnyAsync(tm => tm.UserId == userId);
    }
    //移除用户的所有连接并从 SignalR 组中移除
    private async Task RemoveUserFromGroupAsync(
    int userId, int teamId)
    {
        var connections = _connectionManager
            .GetConnections(userId);

        foreach (var connectionId in connections)
        {
            await _hubContext.Groups.RemoveFromGroupAsync(
                connectionId,
                $"team-{teamId}");
        }

        if (connections.Length > 0)
        {
            await _hubContext.Clients.Clients(connections)
                .SendAsync("TeamRemoved", teamId);
        }
    }
    // 通知队伍成员队伍信息已更改
    private async Task NotifyTeamChangedAsync(int teamId)
    {
        await _hubContext.Clients.Group($"team-{teamId}")
            .SendAsync("TeamChanged");
    }
}