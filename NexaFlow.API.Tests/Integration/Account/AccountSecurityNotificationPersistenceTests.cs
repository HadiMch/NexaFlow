using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed partial class AccountSecurityNotificationPersistenceTests
{
    [Fact]
    public async Task ValidNotification_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var notification = CreateNotification();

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

            Assert.Equal(
                notification.UserId,
                stored.UserId);

            Assert.Equal(
                notification.EventId,
                stored.EventId);

            Assert.Equal(
                notification.RecipientEmail,
                stored.RecipientEmail);

            Assert.Equal(
                AccountSecurityNotificationType.EmailChanged,
                stored.Type);

            Assert.Equal(
                AccountSecurityNotificationStatus.Pending,
                stored.Status);

            Assert.Equal(0, stored.AttemptCount);

            Assert.Null(stored.LastAttemptAt);
            Assert.Null(stored.DeliveredAt);
            Assert.Null(stored.FailedAt);
            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);
        }
        finally
        {
            await CleanupAsync(
                fixture,
                notification.UserId);
        }
    }

    [Fact]
    public async Task DuplicateSecurityEvent_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var first = CreateNotification();

        var second = CreateNotification();

        second.UserId = first.UserId;
        second.EventId = first.EventId;

        try
        {
            fixture.Db.AccountSecurityNotifications
                .Add(first);

            await fixture.Db.SaveChangesAsync();

            fixture.Db.AccountSecurityNotifications
                .Add(second);

            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => fixture.Db.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                PostgresErrorCodes.UniqueViolation,
                postgresException.SqlState);

            Assert.Equal(
                "UX_AccountSecurityNotifications_Type_EventId",
                postgresException.ConstraintName);
        }
        finally
        {
            await CleanupAsync(
                fixture,
                first.UserId);
        }
    }
}
