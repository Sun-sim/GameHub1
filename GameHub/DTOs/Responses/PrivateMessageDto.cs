namespace GameHub.DTOs;

public class PrivateMessageDto
{
    public int SenderId { get; set; }

    public int ReceiverId { get; set; }

    public string Nickname { get; set; } = "";

    public string Content { get; set; } = "";

    public DateTime SentAt { get; set; }

    public int Id { get; set; }

    public int ConversationId { get; set; }

    public bool IsRead { get; set; }
}