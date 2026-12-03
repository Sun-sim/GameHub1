namespace GameHub.Models
{
    public class TeamMember
    {
        public int UserId { get; set; }

        public int TeamId { get; set; }

        public User User { get; set; } = null!;

        public Team Team { get; set; } = null!;

        public DateTime JoinedAt { get; set; }
            = DateTime.UtcNow;
    }
}