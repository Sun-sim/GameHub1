using GameHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameHub.Data.Config;

public class PrivateMessageConfig
    : IEntityTypeConfiguration<PrivateMessage>
{
    public void Configure(
        EntityTypeBuilder<PrivateMessage> builder)
    {
        builder.ToTable("PrivateMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Content)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new
        {
            m.ConversationId,
            m.SentAt
        });
    }
}