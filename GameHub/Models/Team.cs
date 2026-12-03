namespace GameHub.Models;

public class Team
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Game { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int MaxPlayers { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsClosed { get; set; } = false;

    // 发布者外键
    public int CreatorId { get; set; }

    // 发布者导航属性
    public User Creator { get; set; } = null!;

    public ICollection<TeamMember> Members { get; set; }
            = new List<TeamMember>();
}