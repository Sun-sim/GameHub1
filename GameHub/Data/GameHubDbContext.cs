using GameHub.Models;
using Microsoft.EntityFrameworkCore;

namespace GameHub.Data;

public class GameHubDbContext : DbContext
{
    public GameHubDbContext(
        DbContextOptions<GameHubDbContext> options)
        : base(options)
    {
    }

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<User> Users  => Set<User>();

    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public DbSet<PrivateConversation> PrivateConversations
        => Set<PrivateConversation>();

    public DbSet<PrivateMessage> PrivateMessages
        => Set<PrivateMessage>();

    public DbSet<Post> Posts => Set<Post>();

    public DbSet<PostComment> PostComments => Set<PostComment>();

    public DbSet<PostLike> PostLikes => Set<PostLike>();
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(GameHubDbContext).Assembly);
    }
}