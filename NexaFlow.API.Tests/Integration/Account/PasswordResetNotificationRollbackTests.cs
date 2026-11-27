using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetNotificationRollbackTests
{
    [Fact]
    public async Task NotificationPersistenceFailure_RollsBackPasswordReset()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-notification-rollback");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        Guid existingNotificationId;

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var writer =
                new AccountSecurityNotificationOutboxWriter(
                    fixture.Db,
                    TimeProvider.System);

            existingNotificationId =
                await writer.EnqueuePasswordResetAsync(request);

            await transaction.CommitAsync();
        }

        fixture.Db.ChangeTracker.Clear();

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => ConfirmAsync(
                fixture,
                CreateDto(request.Id, token)));

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_AccountSecurityNotifications_Type_EventId",
            postgres.ConstraintName);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(existingNotificationId, notification.Id);
        Assert.Equal(AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Empty(fixture.EmailSender.Messages);

        var removed = await fixture.Db.AccountSecurityNotifications
            .Where(item =>
                item.Id == existingNotificationId &&
                item.UserId == user.Id)
            .ExecuteDeleteAsync();

        Assert.Equal(1, removed);

        var retry = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token));

        Assert.True(retry.Succeeded);

        var recoveredNotification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(request.Id, recoveredNotification.EventId);
        Assert.NotEqual(
            existingNotificationId,
            recoveredNotification.Id);
    }
}
