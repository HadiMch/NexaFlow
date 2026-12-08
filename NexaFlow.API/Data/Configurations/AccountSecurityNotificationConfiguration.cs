using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexaFlow.API.Models;

namespace NexaFlow.API.Data.Configurations;

public sealed class AccountSecurityNotificationConfiguration
    : IEntityTypeConfiguration<AccountSecurityNotification>
{
    public void Configure(
        EntityTypeBuilder<AccountSecurityNotification> entity)
    {
        entity.ToTable(
            "AccountSecurityNotifications",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_AttemptCount",
                    "\"AttemptCount\" >= 0");

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_Type",
                    "\"Type\" IN ('EmailChanged', 'PasswordChanged', 'PasswordReset', 'MfaEnabled', 'MfaDisabled', 'MfaRecoveryCodesRegenerated')");

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_Status",
                    "\"Status\" IN " +
                    "('Pending', 'Processing', 'Delivered', 'Failed')");

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_NextAttempt",
                    "\"NextAttemptAt\" >= \"CreatedAt\"");

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_Lease",
                    """
                    (
                        "Status" = 'Processing'
                        AND "LeaseId" IS NOT NULL
                        AND "LeaseExpiresAt" IS NOT NULL
                    )
                    OR
                    (
                        "Status" <> 'Processing'
                        AND "LeaseId" IS NULL
                        AND "LeaseExpiresAt" IS NULL
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_DeliveredAt",
                    """
                    (
                        "Status" = 'Delivered'
                        AND "DeliveredAt" IS NOT NULL
                    )
                    OR
                    (
                        "Status" <> 'Delivered'
                        AND "DeliveredAt" IS NULL
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_AccountSecurityNotifications_FailedAt",
                    """
                    (
                        "Status" = 'Failed'
                        AND "FailedAt" IS NOT NULL
                    )
                    OR
                    (
                        "Status" <> 'Failed'
                        AND "FailedAt" IS NULL
                    )
                    """);
            });

        entity.HasKey(item => item.Id);

        entity.Property(item => item.UserId)
            .IsRequired()
            .HasMaxLength(450);

        entity.Property(item => item.Type)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        entity.Property(item => item.EventId)
            .IsRequired();

        entity.Property(item => item.RecipientEmail)
            .HasMaxLength(254)
            .IsRequired();

        entity.Property(item => item.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        entity.Property(item => item.CreatedAt)
            .IsRequired();

        entity.Property(item => item.NextAttemptAt)
            .IsRequired();

        entity.Property(item => item.AttemptCount)
            .IsRequired();

        entity.Property(item => item.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        entity.HasIndex(item => new
            {
                item.Type,
                item.EventId
            })
            .IsUnique()
            .HasDatabaseName(
                "UX_AccountSecurityNotifications_Type_EventId");

        entity.HasIndex(item => new
            {
                item.Status,
                item.NextAttemptAt,
                item.CreatedAt,
                item.Id
            })
            .HasDatabaseName(
                "IX_AccountSecurityNotifications_DeliveryQueue");

        entity.HasIndex(item => new
            {
                item.Status,
                item.LeaseExpiresAt,
                item.Id
            })
            .HasDatabaseName(
                "IX_AccountSecurityNotifications_ExpiredLease");

        entity.HasIndex(item => new
            {
                item.Status,
                item.DeliveredAt,
                item.Id
            })
            .HasDatabaseName(
                "IX_AccountSecurityNotifications_DeliveredRetention");

        entity.HasIndex(item => new
            {
                item.Status,
                item.FailedAt,
                item.Id
            })
            .HasDatabaseName(
                "IX_AccountSecurityNotifications_FailedRetention");

        entity.HasIndex(item => item.UserId);
    }
}