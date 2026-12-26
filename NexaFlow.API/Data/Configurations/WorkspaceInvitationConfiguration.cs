using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspaceInvitationConfiguration
    : IEntityTypeConfiguration<WorkspaceInvitation>
{
    public void Configure(
        EntityTypeBuilder<WorkspaceInvitation> entity)
    {
        entity.ToTable("WorkspaceInvitations", table =>
        {
            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_TerminalState",
                """
                num_nonnulls(
                    "AcceptedAt",
                    "DeclinedAt",
                    "RevokedAt"
                ) <= 1
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_AcceptanceIdentity",
                """
                ("AcceptedAt" IS NULL AND "AcceptedByUserId" IS NULL)
                OR
                ("AcceptedAt" IS NOT NULL AND
                 "AcceptedByUserId" IS NOT NULL AND
                 length(btrim("AcceptedByUserId")) > 0)
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_AcceptedAt",
                """
                "AcceptedAt" IS NULL OR
                (
                    "AcceptedAt" >= "CreatedAt" AND
                    "AcceptedAt" < "ExpiresAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_DeclinedAt",
                """
                "DeclinedAt" IS NULL OR
                (
                    "DeclinedAt" >= "CreatedAt" AND
                    "DeclinedAt" < "ExpiresAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_RevokedAt",
                """
                "RevokedAt" IS NULL OR
                "RevokedAt" >= "CreatedAt"
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_TokenHash",
                "\"TokenHash\" ~ '^[0-9A-F]{64}$'");

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_Identifiers",
                """
                "Id" <> '00000000-0000-0000-0000-000000000000' AND
                "WorkspaceId" <> '00000000-0000-0000-0000-000000000000' AND
                "ConcurrencyStamp" <> '00000000-0000-0000-0000-000000000000'
                """);

            table.HasCheckConstraint(
                "CK_WorkspaceInvitations_RequiredValues",
                """
                length(btrim("InvitedByUserId")) > 0 AND
                length(btrim("RecipientEmail")) > 0 AND
                length(btrim("NormalizedRecipientEmail")) > 0
                """);
        });

        entity.HasKey(invitation => invitation.Id);

        entity.Property(invitation => invitation.Id)
            .ValueGeneratedNever();

        entity.HasOne(invitation => invitation.Workspace)
            .WithMany()
            .HasForeignKey(invitation => invitation.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.Property(invitation => invitation.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(invitation => new
        {
            invitation.WorkspaceId,
            invitation.NormalizedRecipientEmail
        })
        .HasDatabaseName("UX_WorkspaceInvitations_PendingRecipient")
        .IsUnique()
        .HasFilter(
            """
            "AcceptedAt" IS NULL AND
            "DeclinedAt" IS NULL AND
            "RevokedAt" IS NULL
            """);

        entity.HasIndex(invitation => invitation.TokenHash)
            .IsUnique();

        entity.HasIndex(invitation => invitation.ExpiresAt);

        entity.HasIndex(invitation => invitation.InvitedByUserId);

        entity.HasIndex(invitation => invitation.AcceptedByUserId);
    }
}
