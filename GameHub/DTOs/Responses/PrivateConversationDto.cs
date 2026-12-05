namespace GameHub.DTOs;

public class PrivateConversationDto
{
    public int Id { get; set; }

    public int OtherUserId { get; set; }

    public string OtherNickname { get; set; } = string.Empty;

    public string? LastMessage { get; set; }

    public DateTime? LastMessageAt { get; set; }

    public int UnreadCount { get; set; }
}