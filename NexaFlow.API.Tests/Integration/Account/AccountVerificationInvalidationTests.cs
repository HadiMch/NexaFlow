using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountVerificationInvalidationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountVerificationInvalidationTests
{
    [Fact]
    public async Task ActiveRequests_AreCancelledAndStampsRotated()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-invalidation");

        var (email, reset) =
            await CreateRequestsAsync(fixture, user);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        await service.InvalidateAsync(user.Id);

        await transaction.CommitAsync();

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.NotNull(storedEmail.CancelledAt);
        Assert.NotNull(storedReset.CancelledAt);

        Assert.Null(storedEmail.ConsumedAt);
        Assert.Null(storedReset.ConsumedAt);

        Assert.NotEqual(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.NotEqual(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);
    }

    [Fact]
    public async Task RolledBackInvalidation_PreservesBothRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-invalidation-rollback");

        var (email, reset) =
            await CreateRequestsAsync(fixture, user);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        await service.InvalidateAsync(user.Id);

        await transaction.RollbackAsync();

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.Null(storedEmail.CancelledAt);
        Assert.Null(storedReset.CancelledAt);

        Assert.Equal(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.Equal(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);
    }

    [Fact]
    public async Task AccountWithoutRequests_CanBeInvalidated()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-invalidation-empty");

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        await service.InvalidateAsync(user.Id);

        await transaction.CommitAsync();

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));
    }
}
