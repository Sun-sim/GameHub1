namespace GameHub.DTOs
{
    public class TeamMemberResponseDto
    {
        public int UserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Nickname { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; }

        public bool IsOwner { get; set; }
    }
}