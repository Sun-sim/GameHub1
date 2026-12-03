namespace GameHub.DTOs
{
    public class TeamResponseDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Game { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int MaxPlayers { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsClosed { get; set; }

        public int MemberCount { get; set; }
        public int CreatorId { get; set; }
    }
}