using System.ComponentModel.DataAnnotations;

namespace GameHub.DTOs;

public class CreateTeamDto
{
    [Required]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Game { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(2, 100)]
    public int MaxPlayers { get; set; }
}