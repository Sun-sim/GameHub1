using GameHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameHub.Data.Config
{
    public class TeamMemberConfig
        : IEntityTypeConfiguration<TeamMember>
    {
        public void Configure(
            EntityTypeBuilder<TeamMember> builder)
        {
            builder.ToTable("TeamMembers");

            // 1. 配置联合主键
            builder.HasKey(tm => new
            {
                tm.UserId,
                tm.TeamId
            });

            builder.HasIndex(tm => tm.UserId)
                .IsUnique();

            // 2. 配置与 User 的关系
            builder.HasOne(tm => tm.User)
                .WithMany(u => u.TeamMemberships)
                .HasForeignKey(tm => tm.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. 配置与 Team 的关系
            builder.HasOne(tm => tm.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(tm => tm.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}