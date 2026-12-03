using Microsoft.AspNetCore.Identity;

namespace GameHub.Models
{
    public class User
    {
        public int Id { get; set; }


        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Nickname { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsDisabled { get; set; } = false;

        // 用户发布的所有招募信息
        public ICollection<Team> CreatedTeams { get; set; }
            = new List<Team>();

        public ICollection<TeamMember> TeamMemberships { get; set; }
            = new List<TeamMember>();
    }
}
