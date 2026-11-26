using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed partial class AccountSecurityNotificationPersistenceTests
{
    [Theory]
    [InlineData("negative-attempts",
        "CK_AccountSecurityNotifications_AttemptCount")]
    [InlineData("invalid-type",
        "CK_AccountSecurityNotifications_Type")]
    [InlineData("invalid-status",
        "CK_AccountSecurityNotifications_Status")]
    [InlineData("invalid-next-attempt",
        "CK_AccountSecurityNotifications_NextAttempt")]
    [InlineData("processing-without-lease",
        "CK_AccountSecurityNotifications_Lease")]
    [InlineData("pending-with-lease",
        "CK_AccountSecurityNotifications_Lease")]
    [InlineData("delivered-without-timestamp",
        "CK_AccountSecurityNotifications_DeliveredAt")]
    [InlineData("pending-with-delivered-timestamp",
        "CK_AccountSecurityNotifications_DeliveredAt")]
    [InlineData("failed-without-timestamp",
        "CK_AccountSecurityNotifications_FailedAt")]
    [InlineData("pending-with-failed-timestamp",
        "CK_AccountSecurityNotifications_FailedAt")]
    public async Task InvalidNotification_IsRejectedByDatabase(
        string scenario,
        string expectedConstraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var notification = CreateNotification();

        switch (scenario)
        {
            case "negative-attempts":
                notification.AttemptCount = -1;
                break;

            case "invalid-type":
                notification.Type =
                    (AccountSecurityNotificationType)999;
                break;

            case "invalid-status":
                notification.Status =
                    (AccountSecurityNotificationStatus)999;
                break;

            case "invalid-next-attempt":
                notification.NextAttemptAt =
                    notification.CreatedAt.AddMinutes(-1);
                break;

            case "processing-without-lease":
                notification.Status =
                    AccountSecurityNotificationStatus
                        .Processing;
                break;

            case "pending-with-lease":
                notification.LeaseId = Guid.NewGuid();

                notification.LeaseExpiresAt =
                    notification.CreatedAt.AddMinutes(2);
                break;

            case "delivered-without-timestamp":
                notification.Status =
                    AccountSecurityNotificationStatus
                        .Delivered;
                break;

            case "pending-with-delivered-timestamp":
                notification.DeliveredAt =
                    notification.CreatedAt;
                break;

            case "failed-without-timestamp":
                notification.Status =
                    AccountSecurityNotificationStatus
                        .Failed;
                break;

            case "pending-with-failed-timestamp":
                notification.FailedAt =
                    notification.CreatedAt;
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(scenario));
        }

        try
        {
            fixture.Db.AccountSecurityNotifications
                .Add(notification);

            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => fixture.Db.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.CheckViolation,
                postgresException.SqlState);

            Assert.Equal(
                expectedConstraint,
                postgresException.ConstraintName);
        }
        finally
        {
            await CleanupAsync(
                fixture,
                notification.UserId);
        }
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Processing)]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task ValidNotificationState_CanBePersisted(
        AccountSecurityNotificationStatus status)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var notification = CreateNotification();

        notification.Status = status;
        notification.AttemptCount = 1;
        notification.LastAttemptAt =
            notification.CreatedAt;

        switch (status)
        {
            case AccountSecurityNotificationStatus.Processing:
                notification.LeaseId = Guid.NewGuid();

                notification.LeaseExpiresAt =
                    notification.CreatedAt.AddMinutes(2);
                break;

            case AccountSecurityNotificationStatus.Delivered:
                notification.DeliveredAt =
                    notification.CreatedAt;
                break;

            case AccountSecurityNotificationStatus.Failed:
                notification.FailedAt =
                    notification.CreatedAt;
                break;
        }

        try
        {
            fixture.Db.AccountSecurityNotifications
                .Add(notification);

            await fixture.Db.SaveChangesAsync();

            fixture.Db.ChangeTracker.Clear();

            var stored = await fixture.Db
                .AccountSecurityNotifications
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == notification.Id);

            Assert.Equal(status, stored.Status);

            Assert.Equal(1, stored.AttemptCount);

            Assert.NotNull(stored.LastAttemptAt);
        }
        finally
        {
            await CleanupAsync(
                fixture,
                notification.UserId);
        }
    }

    private static AccountSecurityNotification
        CreateNotification()
    {
        var now = DateTime.UtcNow;

        return new AccountSecurityNotification
        {
            UserId =
                $"notification-test-{Guid.NewGuid():N}",

            Type =
                AccountSecurityNotificationType.EmailChanged,

            EventId = Guid.NewGuid(),

            RecipientEmail =
                $"notification-{Guid.NewGuid():N}@example.com",

            Status =
                AccountSecurityNotificationStatus.Pending,

            CreatedAt = now,

            NextAttemptAt = now
        };
    }

    private static async Task CleanupAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.AccountSecurityNotifications
            .Where(item => item.UserId == userId)
            .ExecuteDeleteAsync();
    }
}
