using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class PendingAccountRegistrationConfiguration
    : IEntityTypeConfiguration<PendingAccountRegistration>
{
    public void Configure(
        EntityTypeBuilder<PendingAccountRegistration> entity)
    {
        entity.ToTable("PendingAccountRegistrations", table =>
        {
            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_Expiration",
                "\"ExpiresAt\" > \"CreatedAt\"");

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_TerminalState",
                "\"ConsumedAt\" IS NULL OR \"CancelledAt\" IS NULL");

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_ConsumedAt",
                """
                "ConsumedAt" IS NULL OR
                (
                    "ConsumedAt" >= "CreatedAt"
                    AND "ConsumedAt" < "ExpiresAt"
                )
                """);

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_CancelledAt",
                """
                "CancelledAt" IS NULL OR
                "CancelledAt" >= "CreatedAt"
                """);

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_TokenHash",
                "\"TokenHash\" ~ '^[0-9A-F]{64}$'");

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_Identifiers",
                """
                "Id" <> '00000000-0000-0000-0000-000000000000'
                AND
                "ConcurrencyStamp" <> '00000000-0000-0000-0000-000000000000'
                """);

            table.HasCheckConstraint(
                "CK_PendingAccountRegistrations_RequiredValues",
                """
                length(btrim("Email")) > 0
                AND length(btrim("NormalizedEmail")) > 0
                AND length(btrim("WorkspaceName")) > 0
                AND length(btrim("SecurityStamp")) > 0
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

        entity.HasIndex(request => request.UserId);

        entity.HasIndex(request => request.UserId, "ActiveRegistration")
            .HasDatabaseName("UX_PendingAccountRegistrations_ActiveUser")
            .IsUnique()
            .HasFilter(
                "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");

        entity.HasIndex(
                request => request.NormalizedEmail,
                "ActiveRegistrationEmail")
            .HasDatabaseName("UX_PendingAccountRegistrations_ActiveEmail")
            .IsUnique()
            .HasFilter(
                "\"ConsumedAt\" IS NULL AND \"CancelledAt\" IS NULL");

        entity.HasIndex(request => request.ExpiresAt);
    }
}
