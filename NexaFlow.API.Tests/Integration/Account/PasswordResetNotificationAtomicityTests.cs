using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordNotificationRollbackTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetNotificationAtomicityTests
{
    [Fact]
    public async Task OutboxFailure_RollsBackCrossWorkflowInvalidation()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-outbox-atomicity");

        var userId = user.Id;
        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;
        var originalConcurrencyStamp = user.ConcurrencyStamp;

        var (email, temporaryReset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Remove(temporaryReset);
        await fixture.Db.SaveChangesAsync();

        var (reset, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<PasswordResetConfirmationService>();

        var dto = CreateDto(reset.Id, token);

        fixture.NotificationFailure.Arm(userId);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => service.ConfirmAsync(dto));

        AssertPersistenceFailure(exception);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == userId &&
                item.Type == AccountSecurityEventType.PasswordResetCompleted));


        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());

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

        var retry = await service.ConfirmAsync(dto);

        Assert.True(retry.Succeeded);

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .CountAsync(item =>
                item.UserId == userId &&
                item.Type == AccountSecurityEventType.PasswordResetCompleted));


        storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.NotNull(storedEmail.CancelledAt);
        Assert.NotNull(storedReset.ConsumedAt);
        Assert.Null(storedReset.CancelledAt);

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordReset,
            notification.Type);

        Assert.Equal(reset.Id, notification.EventId);

        var account = await fixture.ReloadUserAsync(userId);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));
    }
}
