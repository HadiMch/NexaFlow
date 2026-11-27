using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordSecurityNotificationOutboxTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PasswordEvent_CanBePersisted(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-outbox-persistence");

        var eventId = Guid.NewGuid();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var writer = new AccountSecurityNotificationOutboxWriter(
            fixture.Db,
            TimeProvider.System);

        var notificationId = reset
            ? await writer.EnqueuePasswordResetAsync(
                new PendingPasswordReset
                {
                    Id = eventId,
                    UserId = user.Id,
                    OriginalEmail = user.Email!
                })
            : await writer.EnqueuePasswordChangedAsync(
                eventId,
                user.Id,
                user.Email!);

        await transaction.CommitAsync();

        var stored = await fixture.Db.AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item => item.Id == notificationId);

        Assert.Equal(
            reset
                ? AccountSecurityNotificationType.PasswordReset
                : AccountSecurityNotificationType.PasswordChanged,
            stored.Type);

        Assert.Equal(eventId, stored.EventId);
        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(user.Email, stored.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Equal(stored.CreatedAt, stored.NextAttemptAt);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RolledBackEvent_IsNotPersisted(bool reset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-outbox-rollback");

        var eventId = Guid.NewGuid();

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var writer =
                new AccountSecurityNotificationOutboxWriter(
                    fixture.Db,
                    TimeProvider.System);

            if (reset)
            {
                await writer.EnqueuePasswordResetAsync(
                    new PendingPasswordReset
                    {
                        Id = eventId,
                        UserId = user.Id,
                        OriginalEmail = user.Email!
                    });
            }
            else
            {
                await writer.EnqueuePasswordChangedAsync(
                    eventId,
                    user.Id,
                    user.Email!);
            }

            await transaction.RollbackAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.False(
            await fixture.Db.AccountSecurityNotifications
                .AnyAsync(item => item.EventId == eventId));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
