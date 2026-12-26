using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AiGenerationUsageConfiguration
    : IEntityTypeConfiguration<AiGenerationUsage>
{
    public void Configure(
        EntityTypeBuilder<AiGenerationUsage> builder)
    {
        builder.ToTable("AiGenerationUsages", table =>
        {
            table.HasCheckConstraint(
                "CK_AiGenerationUsages_Status",
                "\"Status\" IN ('Reserved', 'Completed', 'Failed', 'Cancelled')");

            table.HasCheckConstraint(
                "CK_AiGenerationUsages_Tokens",
                "(\"PromptTokens\" IS NULL OR \"PromptTokens\" >= 0) AND " +
                "(\"CompletionTokens\" IS NULL OR \"CompletionTokens\" >= 0)");

            table.HasCheckConstraint(
                "CK_AiGenerationUsages_Completion",
                "(\"Status\" = 'Reserved' AND \"CompletedAt\" IS NULL) OR " +
                "(\"Status\" <> 'Reserved' AND \"CompletedAt\" IS NOT NULL " +
                "AND \"CompletedAt\" >= \"StartedAt\")");
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(item => item.Status)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(item => item.Model)
            .HasMaxLength(160);

        builder.HasIndex(item => item.LeaseId)
            .IsUnique();

        builder.HasIndex(item => new
        {
            item.UserId,
            item.StartedAt
        });

        builder.HasIndex(item => new
        {
            item.WorkspaceId,
            item.StartedAt
        });

        builder.HasIndex(item => new
        {
            item.Status,
            item.StartedAt
        });
    }
}
