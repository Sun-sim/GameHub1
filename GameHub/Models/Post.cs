namespace GameHub.Models;

public class Post
{
    public int Id { get; set; }

    public int AuthorId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public User Author { get; set; } = null!;

    public ICollection<PostComment> Comments { get; set; }
        = new List<PostComment>();

    public ICollection<PostLike> Likes { get; set; }
        = new List<PostLike>();
}