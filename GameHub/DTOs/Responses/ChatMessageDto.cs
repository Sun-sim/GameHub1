namespace GameHub.DTOs;

public class ChatMessageDto
{
    public int TeamId { get; set; }

    public int SenderId { get; set; }

    public string Nickname { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
}