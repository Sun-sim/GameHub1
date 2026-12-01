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

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(GameHubDbContext).Assembly);
    }
}