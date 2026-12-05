namespace GameHub.Models;

public class PrivateMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    public int SenderId { get; set; }

    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
        = DateTime.UtcNow;

    public bool IsRead { get; set; } = false;

    public PrivateConversation Conversation { get; set; }
        = null!;

    public User Sender { get; set; } = null!;
}