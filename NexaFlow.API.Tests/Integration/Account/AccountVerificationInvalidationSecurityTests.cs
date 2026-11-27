using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountVerificationInvalidationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountVerificationInvalidationSecurityTests
{
    [Fact]
    public async Task OtherAccountRequests_RemainUnchanged()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invalidation-owner");

        var other = await fixture.CreateUserAsync(
            "invalidation-other");

        await CreateRequestsAsync(fixture, owner);

        var (email, reset) =
            await CreateRequestsAsync(fixture, other);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        await service.InvalidateAsync(owner.Id);

        await transaction.CommitAsync();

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TerminalRequests_RemainUnchanged(bool consumed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "invalidation-terminal");

        var (email, reset) =
            await CreateRequestsAsync(fixture, user);

        if (consumed)
        {
            email.ConsumedAt = email.CreatedAt;
            reset.ConsumedAt = reset.CreatedAt;
        }
        else
        {
            email.CancelledAt = email.CreatedAt;
            reset.CancelledAt = reset.CreatedAt;
        }

        await fixture.Db.SaveChangesAsync();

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

        Assert.Equal(email.ConsumedAt, storedEmail.ConsumedAt);
        Assert.Equal(email.CancelledAt, storedEmail.CancelledAt);
        Assert.Equal(reset.ConsumedAt, storedReset.ConsumedAt);
        Assert.Equal(reset.CancelledAt, storedReset.CancelledAt);

        Assert.Equal(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.Equal(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);
    }

    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.InvalidateAsync("synthetic-user"));
    }

    [Fact]
    public async Task CancelledOperation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new AccountVerificationInvalidationService(
            fixture.Db, TimeProvider.System);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.InvalidateAsync(
                "synthetic-user",
                cancellation.Token));
    }
}
