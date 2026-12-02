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
public class TeamsController : ControllerBase
{
    private readonly GameHubDbContext _context;

    public TeamsController(GameHubDbContext context)
    {
        _context = context;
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
            query = query.Where(t => t.Title.Contains(keyword) || t.Description.Contains(keyword));
        }

        var totalCount = await query.CountAsync();
        //var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var teams = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();


        return Ok(new PagedResult<TeamResponseDto>(
            totalCount, page, pageSize, teams.Select(ToResponseDto).ToList()));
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

        return Ok(ToResponseDto(team));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateTeam(
        CreateTeamDto dto)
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
        if(user == null)
        {
            return Unauthorized("用户不存在");
        }
        if (user.IsDisabled)
        {
            return StatusCode(403, "用户已被禁用，无法创建队伍");
        }
        var team = new Team
        {
            Title = dto.Title,
            Game = dto.Game,
            Description = dto.Description,
            MaxPlayers = dto.MaxPlayers,
            CreatedAt = DateTime.UtcNow,
            IsClosed = false
            
        };
        team.CreatorId = creatorId;

        _context.Teams.Add(team);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTeamById),
            new { id = team.Id },
            ToResponseDto(team));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTeam(
    int id, UpdateTeamDto dto)
    {
        // 1. 验证当前用户
        var (userId, userError) =
            await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        // 2. 查询招募并验证归属
        var (team, teamError) =
            await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        // 3. 修改实体
        team!.Title = dto.Title;
        team.Game = dto.Game;
        team.Description = dto.Description;
        team.MaxPlayers = dto.MaxPlayers;

        // 4. 保存修改
        await _context.SaveChangesAsync();

        // 5. 返回结果
        return Ok(ToResponseDto(team));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var (userId, userError) = await ValidateCurrentUserAsync();
        if(userError != null)
        {
            return userError;
        }

        var (team, teamError) = await GetOwnedTeamAsync(id, userId);
        
        if (teamError != null)
        {
            return teamError;
        }

        _context.Teams.Remove(team!);
        await _context.SaveChangesAsync();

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

        return Ok(ToResponseDto(team));
    }

    [Authorize]
    [HttpPatch("{id:int}/reopen")]
    public async Task<IActionResult> ReopenTeam(int id)
    {
        // 1. 验证当前用户
        var (userId, userError) = await ValidateCurrentUserAsync();

        if (userError != null)
        {
            return userError;
        }

        // 2. 查询招募并验证归属
        var (team, teamError) = await GetOwnedTeamAsync(id, userId);

        if (teamError != null)
        {
            return teamError;
        }

        // 3. 检查招募状态
        if (!team!.IsClosed)
        {
            return Conflict("该招募已经开启");
        }

        // 4. 重开招募
        team.IsClosed = false;

        await _context.SaveChangesAsync();

        // 5. 返回结果
        return Ok(ToResponseDto(team));
    }

    private async Task<(int UserId, IActionResult? Error)>
    ValidateCurrentUserAsync()
    {
        // 1. 获取当前用户 Id
        var userId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(userId, out int id))
        {
            return (0, Unauthorized("用户身份无效"));
        }

        // 2. 查询数据库
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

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
        return (id, null);
    }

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

    private static TeamResponseDto ToResponseDto(Team team)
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
            CreatorId = team.CreatorId
        };
    }
}