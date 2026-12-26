using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspaceOwnershipTransferConfiguration
    : IEntityTypeConfiguration<WorkspaceOwnershipTransfer>
{
    public void Configure(
        EntityTypeBuilder<WorkspaceOwnershipTransfer> entity)
    {
        entity.ToTable("WorkspaceOwnershipTransfers", table =>
        {
            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_TerminalState",
                """
                num_nonnulls(
                    "AcceptedAt",
                    "DeclinedAt",
                    "CancelledAt"
                ) <= 1
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_AcceptedAt",
                """
                "AcceptedAt" IS NULL OR
                (
                    "AcceptedAt" >= "CreatedAt" AND
                    "AcceptedAt" < "ExpiresAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_DeclinedAt",
                """
                "DeclinedAt" IS NULL OR
                (
                    "DeclinedAt" >= "CreatedAt" AND
                    "DeclinedAt" < "ExpiresAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_CancelledAt",
                """
                "CancelledAt" IS NULL OR
                "CancelledAt" >= "CreatedAt"
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_Participants",
                """
                length(btrim("RequestedByUserId")) > 0 AND
                length(btrim("RecipientUserId")) > 0 AND
                "RequestedByUserId" <> "RecipientUserId"
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceOwnershipTransfers_Identifiers",
                """
                "Id" <> '00000000-0000-0000-0000-000000000000' AND
                "WorkspaceId" <> '00000000-0000-0000-0000-000000000000' AND
                "ConcurrencyStamp" <> '00000000-0000-0000-0000-000000000000'
                """);
        });

        entity.HasKey(transfer => transfer.Id);

        entity.Property(transfer => transfer.Id)
            .ValueGeneratedNever();

        entity.HasOne(transfer => transfer.Workspace)
            .WithMany()
            .HasForeignKey(transfer => transfer.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.Property(transfer => transfer.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(transfer => transfer.WorkspaceId)
            .HasDatabaseName(
                "UX_WorkspaceOwnershipTransfers_PendingWorkspace")
            .IsUnique()
            .HasFilter(
                """
                "AcceptedAt" IS NULL AND
                "DeclinedAt" IS NULL AND
                "CancelledAt" IS NULL
                """);

        entity.HasIndex(transfer => transfer.RequestedByUserId);

        entity.HasIndex(transfer => transfer.RecipientUserId);

        entity.HasIndex(transfer => transfer.ExpiresAt);
    }
}
