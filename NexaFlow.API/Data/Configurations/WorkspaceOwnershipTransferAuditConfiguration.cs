using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class WorkspaceOwnershipTransferAuditConfiguration
    : IEntityTypeConfiguration<WorkspaceOwnershipTransferAuditEvent>
{
    public void Configure(
        EntityTypeBuilder<WorkspaceOwnershipTransferAuditEvent> builder)
    {
        builder.ToTable("WorkspaceOwnershipTransferAuditEvents", table =>
        {
            table.HasCheckConstraint(
                "CK_OwnershipAudit_Identifiers",
                """
                "Id" <> '00000000-0000-0000-0000-000000000000' AND
                "WorkspaceId" <> '00000000-0000-0000-0000-000000000000' AND
                "TransferId" <> '00000000-0000-0000-0000-000000000000'
                """);

            table.HasCheckConstraint(
                "CK_OwnershipAudit_Type",
                "\"Type\" IN (1, 2, 3, 4, 5)");

            table.HasCheckConstraint(
                "CK_OwnershipAudit_Actor",
                "length(btrim(\"ActorUserId\")) > 0");

            table.HasCheckConstraint(
                "CK_OwnershipAudit_Session",
                """
                ("Type" = 5 AND "SessionId" IS NULL) OR
                ("Type" <> 5 AND "SessionId" IS NOT NULL AND
                "SessionId" <> '00000000-0000-0000-0000-000000000000')
                """);
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.ActorUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(item => item.Type)
            .HasConversion<int>();

        builder.Property(item => item.OccurredAt)
            .IsRequired();

        builder.HasOne<WorkspaceOwnershipTransfer>()
            .WithMany()
            .HasForeignKey(item => new
            {
                item.WorkspaceId,
                item.TransferId
            })
            .HasPrincipalKey(item => new
            {
                item.WorkspaceId,
                item.Id
            })
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_OwnershipAudit_Workspace_Transfer");

        builder.HasIndex(item => new
        {
            item.WorkspaceId,
            item.OccurredAt,
            item.Id
        });

        builder.HasIndex(item => new
        {
            item.TransferId,
            item.Type
        }).IsUnique();

        builder.HasIndex(item => item.TransferId)
            .IsUnique()
            .HasFilter("\"Type\" IN (2, 3, 4, 5)")
            .HasDatabaseName("UX_OwnershipAudit_TerminalEvent");
    }
}
