using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspaceLifecycleConfiguration
    : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.Property(item => item.LifecycleStatus)
            .HasConversion<int>()
            .HasDefaultValue(WorkspaceLifecycleStatus.Active)
            .IsRequired();

        builder.Property(item => item.DeletionRequestedByUserId)
            .HasMaxLength(450);

        builder.ToTable("Workspaces", table =>
        {
            table.HasCheckConstraint(
                "CK_Workspaces_LifecycleState",
                """
                (
                    "LifecycleStatus" = 0 AND
                    "DeletionRequestedAt" IS NULL AND
                    "PurgeEligibleAt" IS NULL AND
                    "DeletionRequestedByUserId" IS NULL
                )
                OR
                (
                    "LifecycleStatus" = 1 AND
                    "DeletionRequestedAt" IS NOT NULL AND
                    "PurgeEligibleAt" IS NOT NULL AND
                    "PurgeEligibleAt" > "DeletionRequestedAt" AND
                    "DeletionRequestedByUserId" IS NOT NULL AND
                    length(btrim("DeletionRequestedByUserId")) > 0
                )
                """);
        });

        builder.HasIndex(item => new
        {
            item.LifecycleStatus,
            item.PurgeEligibleAt
        })
        .HasDatabaseName("IX_Workspaces_Lifecycle_PurgeEligibility")
        .HasFilter("\"LifecycleStatus\" = 1");
    }
}
