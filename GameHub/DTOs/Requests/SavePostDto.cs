using System.ComponentModel.DataAnnotations;

namespace GameHub.DTOs;

public class SavePostDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(5000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}