using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed partial class AccountSecurityNotificationOutboxWriterTests
{
    [Fact]
    public async Task ActiveTransaction_PersistsCorrectNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        try
        {
            await using (var transaction =
                await fixture.Db.Database.BeginTransactionAsync())
            {
                var writer = CreateWriter(fixture);

                var notificationId =
                    await writer.EnqueueEmailChangedAsync(
                        request);

                Assert.NotEqual(
                    Guid.Empty,
                    notificationId);

                var notification = await fixture.Db
                    .AccountSecurityNotifications
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == notificationId);

                Assert.Equal(
                    request.UserId,
                    notification.UserId);

                Assert.Equal(
                    request.Id,
                    notification.EventId);

                Assert.Equal(
                    request.OriginalEmail,
                    notification.RecipientEmail);

                Assert.NotEqual(
                    request.NewEmail,
                    notification.RecipientEmail);

                Assert.Equal(
                    AccountSecurityNotificationType.EmailChanged,
                    notification.Type);

                Assert.Equal(
                    AccountSecurityNotificationStatus.Pending,
                    notification.Status);

                Assert.Equal(0, notification.AttemptCount);

                Assert.Equal(
                    notification.CreatedAt,
                    notification.NextAttemptAt);

                Assert.Null(notification.LastAttemptAt);
                Assert.Null(notification.DeliveredAt);
                Assert.Null(notification.FailedAt);
                Assert.Null(notification.LeaseId);
                Assert.Null(notification.LeaseExpiresAt);

                Assert.NotEqual(
                    Guid.Empty,
                    notification.ConcurrencyStamp);

                Assert.Same(
                    transaction,
                    fixture.Db.Database.CurrentTransaction);

                await transaction.CommitAsync();
            }

            fixture.Db.ChangeTracker.Clear();

            Assert.True(
                await fixture.Db.AccountSecurityNotifications
                    .AnyAsync(item =>
                        item.EventId == request.Id));
        }
        finally
        {
            await CleanupAsync(
                fixture,
                request.UserId);
        }
    }

    [Fact]
    public async Task WithoutTransaction_RejectsNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var request = CreateRequest();

        var writer = CreateWriter(fixture);

        Assert.Null(
            fixture.Db.Database.CurrentTransaction);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => writer.EnqueueEmailChangedAsync(
                request));

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item =>
                    item.EventId == request.Id));
    }
}
