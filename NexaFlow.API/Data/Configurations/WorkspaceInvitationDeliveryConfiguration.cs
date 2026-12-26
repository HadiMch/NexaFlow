using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspaceInvitationDeliveryConfiguration
    : IEntityTypeConfiguration<WorkspaceInvitationDelivery>
{
    public void Configure(
        EntityTypeBuilder<WorkspaceInvitationDelivery> entity)
    {
        entity.ToTable("WorkspaceInvitationDeliveries", table =>
        {
            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_Status",
                """
                "Status" IN
                ('Pending', 'Processing', 'Delivered', 'Failed', 'Cancelled')
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_Attempts",
                "\"AttemptCount\" >= 0");

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_NextAttempt",
                "\"NextAttemptAt\" >= \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_Identifiers",
                """
                "Id" <> '00000000-0000-0000-0000-000000000000' AND
                "InvitationId" <> '00000000-0000-0000-0000-000000000000' AND
                "ConcurrencyStamp" <> '00000000-0000-0000-0000-000000000000'
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_ProtectedToken",
                """
                (
                    "Status" IN ('Pending', 'Processing') AND
                    "ProtectedToken" IS NOT NULL AND
                    length(btrim("ProtectedToken")) > 0
                )
                OR
                (
                    "Status" IN ('Delivered', 'Failed', 'Cancelled') AND
                    "ProtectedToken" IS NULL
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_Lease",
                """
                (
                    "Status" = 'Processing' AND
                    "LeaseId" IS NOT NULL AND
                    "LeaseId" <> '00000000-0000-0000-0000-000000000000' AND
                    "LeaseExpiresAt" IS NOT NULL AND
                    "LastAttemptAt" IS NOT NULL AND
                    "LeaseExpiresAt" > "LastAttemptAt"
                )
                OR
                (
                    "Status" <> 'Processing' AND
                    "LeaseId" IS NULL AND
                    "LeaseExpiresAt" IS NULL
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_LastAttempt",
                """
                (
                    "AttemptCount" = 0 AND
                    "LastAttemptAt" IS NULL
                )
                OR
                (
                    "AttemptCount" > 0 AND
                    "LastAttemptAt" IS NOT NULL AND
                    "LastAttemptAt" >= "CreatedAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_DeliveredAt",
                """
                (
                    "Status" = 'Delivered' AND
                    "DeliveredAt" IS NOT NULL AND
                    "LastAttemptAt" IS NOT NULL AND
                    "DeliveredAt" >= "LastAttemptAt"
                )
                OR
                (
                    "Status" <> 'Delivered' AND
                    "DeliveredAt" IS NULL
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_FailedAt",
                """
                (
                    "Status" = 'Failed' AND
                    "FailedAt" IS NOT NULL AND
                    "FailedAt" >= "CreatedAt"
                )
                OR
                (
                    "Status" <> 'Failed' AND
                    "FailedAt" IS NULL
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitationDeliveries_CancelledAt",
                """
                (
                    "Status" = 'Cancelled' AND
                    "CancelledAt" IS NOT NULL AND
                    "CancelledAt" >= "CreatedAt"
                )
                OR
                (
                    "Status" <> 'Cancelled' AND
                    "CancelledAt" IS NULL
                )
                """);
        });

        entity.HasKey(item => item.Id);

        entity.Property(item => item.Id)
            .ValueGeneratedNever();

        entity.HasOne(item => item.Invitation)
            .WithMany()
            .HasForeignKey(item => item.InvitationId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.Property(item => item.ProtectedToken)
            .HasMaxLength(2048);

        entity.Property(item => item.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        entity.Property(item => item.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(item => item.InvitationId)
            .IsUnique()
            .HasDatabaseName(
                "UX_WorkspaceInvitationDeliveries_InvitationId");

        entity.HasIndex(item => new
        {
            item.Status,
            item.NextAttemptAt,
            item.CreatedAt,
            item.Id
        })
        .HasDatabaseName(
            "IX_WorkspaceInvitationDeliveries_Queue");

        entity.HasIndex(item => new
        {
            item.Status,
            item.LeaseExpiresAt,
            item.Id
        })
        .HasDatabaseName(
            "IX_WorkspaceInvitationDeliveries_Lease");

        entity.HasIndex(item => item.DeliveredAt);
        entity.HasIndex(item => item.FailedAt);
        entity.HasIndex(item => item.CancelledAt);
    }
}
