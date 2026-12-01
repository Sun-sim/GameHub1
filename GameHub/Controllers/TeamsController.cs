using GameHub.Data;
using GameHub.DTOs;
using GameHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var teams = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            totalCount,
            totalPages,
            page,
            pageSize,
            teams
        });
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

        return Ok(team);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTeam(
        CreateTeamDto dto)
    {
        var team = new Team
        {
            Title = dto.Title,
            Game = dto.Game,
            Description = dto.Description,
            MaxPlayers = dto.MaxPlayers,
            CreatedAt = DateTime.UtcNow,
            IsClosed = false
        };

        _context.Teams.Add(team);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTeamById),
            new { id = team.Id },
            team);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTeam(int id, UpdateTeamDto dto)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound();
        }

        team.Title = dto.Title;
        team.Game = dto.Game;
        team.Description = dto.Description;
        team.MaxPlayers = dto.MaxPlayers;

        await _context.SaveChangesAsync();

        return Ok(team);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound();
        }

        _context.Teams.Remove(team);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPatch("{id:int}/close")]
    public async Task<IActionResult> CloseTeam(int id)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);

        if(team == null)
        {
            return NotFound();
        }
        if (team.IsClosed)
        {
            return BadRequest("Team is already closed.");
        }

        team.IsClosed = true;
        await _context.SaveChangesAsync();

        return Ok(team);
    }

    [HttpPatch("{id:int}/reopen")]
    public async Task<IActionResult> ReopenTeam(int id)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound();
        }
        if (!team.IsClosed)
        {
            return BadRequest("Team is already open.");
        }

        team.IsClosed = false;
        await _context.SaveChangesAsync();

        return Ok(team);
    }
}