namespace GameHub.DTOs;

public class UpdateTeamDto
{
    public string Title { get; set; } = string.Empty;

    public string Game { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int MaxPlayers { get; set; }
}