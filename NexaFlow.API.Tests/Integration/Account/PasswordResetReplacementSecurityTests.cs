using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Account.PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetReplacementSecurityTests
{
    [Fact]
    public async Task FailedInsertion_RollsBackPreviousCancellation()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-rollback");

        var previous = CreateRequest(user);
        var originalStamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var invalid = CreateRequest(user);
        invalid.TokenHash = "INVALID";

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => store.ReplaceAsync(invalid));

        var remaining = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(previous.Id, remaining.Id);
        Assert.Null(remaining.CancelledAt);
        Assert.Null(remaining.ConsumedAt);

        Assert.Equal(
            originalStamp,
            remaining.ConcurrencyStamp);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TerminalRequests_AreNotModified(bool consumed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-terminal");

        var previous = CreateRequest(
            user,
            DateTime.UtcNow.AddMinutes(-2));

        if (consumed)
        {
            previous.ConsumedAt =
                previous.CreatedAt.AddSeconds(1);
        }
        else
        {
            previous.CancelledAt =
                previous.CreatedAt.AddSeconds(1);
        }

        var originalStamp = previous.ConcurrencyStamp;

        fixture.Db.PendingPasswordResets.Add(previous);
        await fixture.Db.SaveChangesAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        Assert.True(await store.ReplaceAsync(CreateRequest(user)));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingPasswordResets
            .SingleAsync(item => item.Id == previous.Id);

        Assert.Equal(previous.ConsumedAt, stored.ConsumedAt);
        Assert.Equal(previous.CancelledAt, stored.CancelledAt);
        Assert.Equal(originalStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task CancelledOperation_DoesNotPersistRequest()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-cancellation");

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.ReplaceAsync(
                CreateRequest(user),
                cancellation.Token));

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-transaction");

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var store = new PendingPasswordResetStore(
            fixture.Db,
            TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.ReplaceAsync(CreateRequest(user)));

        await transaction.RollbackAsync();
    }
}
