using GameHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameHub.Data.Config;

public class PrivateConversationConfig
    : IEntityTypeConfiguration<PrivateConversation>
{
    public void Configure(
        EntityTypeBuilder<PrivateConversation> builder)
    {
        builder.ToTable("PrivateConversations");

        builder.HasKey(c => c.Id);

        builder.HasOne(c => c.User1)
            .WithMany()
            .HasForeignKey(c => c.User1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.User2)
            .WithMany()
            .HasForeignKey(c => c.User2Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new
        {
            c.User1Id,
            c.User2Id
        }).IsUnique();
    }
}