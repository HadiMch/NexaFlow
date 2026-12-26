using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AiConversationMessageConfiguration
    : IEntityTypeConfiguration<AiConversationMessage>
{
    public void Configure(
        EntityTypeBuilder<AiConversationMessage> builder)
    {
        builder.ToTable("AiConversationMessages", table =>
        {
            table.HasCheckConstraint(
                "CK_AiConversationMessages_Role",
                "\"Role\" IN ('user', 'assistant')");

            table.HasCheckConstraint(
                "CK_AiConversationMessages_Sequence",
                "\"Sequence\" > 0");

            table.HasCheckConstraint(
                "CK_AiConversationMessages_Content",
                "char_length(btrim(\"Content\")) BETWEEN 1 AND 524288");
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Role)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(item => item.Content)
            .IsRequired()
            .HasMaxLength(524288);

        builder.Property(item => item.Model)
            .HasMaxLength(160);

        builder.HasIndex(item => new
        {
            item.ConversationId,
            item.Sequence
        }).IsUnique();

        builder.HasIndex(item => new
        {
            item.ConversationId,
            item.RequestId,
            item.Role
        })
        .IsUnique()
        .HasFilter("\"RequestId\" IS NOT NULL");

        builder.HasOne(item => item.Conversation)
            .WithMany(item => item.Messages)
            .HasForeignKey(item => item.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
