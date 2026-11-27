using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordNotificationRollbackTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordNotificationRollbackTests
{
    [Fact]
    public async Task OutboxFailure_RollsBackEntirePasswordChange()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-change-outbox-failure");

        var userId = user.Id;
        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;
        var originalConcurrencyStamp = user.ConcurrencyStamp;

        var (email, reset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        var service = CreateService(fixture);

        fixture.NotificationFailure.Arm(userId);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => service.ChangePasswordAsync(
                user,
                CreateRequest()));

        AssertPersistenceFailure(exception);

        Assert.Null(fixture.Db.Database.CurrentTransaction);
        Assert.Empty(fixture.Db.ChangeTracker.Entries());

        await AssertAccountUnchangedAsync(
            fixture,
            userId,
            originalHash,
            originalStamp,
            originalConcurrencyStamp);

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.Null(storedEmail.CancelledAt);
        Assert.Null(storedEmail.ConsumedAt);
        Assert.Equal(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.Null(storedReset.CancelledAt);
        Assert.Null(storedReset.ConsumedAt);
        Assert.Equal(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(userId);

        var retry = await service.ChangePasswordAsync(
            account,
            CreateRequest());

        Assert.True(retry.Succeeded);

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordChanged,
            notification.Type);

        storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.NotNull(storedEmail.CancelledAt);
        Assert.NotNull(storedReset.CancelledAt);

        account = await fixture.ReloadUserAsync(userId);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));
    }
}
