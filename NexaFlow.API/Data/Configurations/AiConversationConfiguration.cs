using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AiConversationConfiguration
    : IEntityTypeConfiguration<AiConversation>
{
    public void Configure(EntityTypeBuilder<AiConversation> builder)
    {
        builder.ToTable("AiConversations");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(item => item.Title)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(item => item.ConcurrencyStamp)
            .IsConcurrencyToken();

        builder.HasIndex(item => new
        {
            item.UserId,
            item.WorkspaceId,
            item.UpdatedAt,
            item.Id
        }).IsDescending(false, false, true, true);

        builder.HasIndex(item => item.WorkspaceId);

        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Workspace)
            .WithMany()
            .HasForeignKey(item => item.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
