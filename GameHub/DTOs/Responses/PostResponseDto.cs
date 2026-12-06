namespace GameHub.DTOs;

public class PostResponseDto
{
    public int Id { get; set; }

    public int AuthorId { get; set; }

    public string AuthorNickname { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int CommentCount { get; set; }

    public int LikeCount { get; set; }
}