using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class PendingPasswordResetConfiguration
    : IEntityTypeConfiguration<PendingPasswordReset>
{
    public void Configure(
        EntityTypeBuilder<PendingPasswordReset> entity)
    {
        entity.ToTable(
            "PendingPasswordResets",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_Expiration",
                    "\"ExpiresAt\" > \"CreatedAt\"");

                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_TerminalState",
                    "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");

                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_ConsumedAt",
                    """
                    "ConsumedAt" IS NULL OR
                    (
                        "ConsumedAt" >= "CreatedAt"
                        AND "ConsumedAt" < "ExpiresAt"
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_CancelledAt",
                    """
                    "CancelledAt" IS NULL OR
                    "CancelledAt" >= "CreatedAt"
                    """);

                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_TokenHash",
                    "\"TokenHash\" ~ '^[0-9A-F]{64}$'");

                table.HasCheckConstraint(
                    "CK_PendingPasswordResets_Identifiers",
                    """
                    "Id" <> '00000000-0000-0000-0000-000000000000'
                    AND
                    "ConcurrencyStamp" <> '00000000-0000-0000-0000-000000000000'
                    """);
            });

        entity.HasKey(request => request.Id);

        entity.HasOne(request => request.User)
            .WithMany()
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.Property(request => request.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(request => request.UserId)
            .HasDatabaseName("IX_PendingPasswordResets_UserId");

        entity.HasIndex(request => request.UserId,
                "ActivePasswordReset")
            .HasDatabaseName("UX_PendingPasswordResets_ActiveUser")
            .IsUnique()
            .HasFilter(
                "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");

        entity.HasIndex(request => request.ExpiresAt);
    }
}
