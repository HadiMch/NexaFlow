using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeIssuanceTransactionTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-issuance-transaction");

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.ReplaceForAccountAsync(
                CreateRequest(user), user.SecurityStamp!));

        Assert.Same(
            transaction,
            fixture.Db.Database.CurrentTransaction);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task UnrelatedPendingChanges_AreNotPersisted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-issuance-owner");

        var other = await fixture.CreateUserAsync(
            "email-issuance-other");

        var originalName = other.FirstName;

        other.FirstName = "Uncommitted modification";

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.ReplaceForAccountAsync(
                CreateRequest(user), user.SecurityStamp!));

        Assert.True(fixture.Db.ChangeTracker.HasChanges());

        var stored = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(originalName, stored.FirstName);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task PreCancelledRequest_IsNotPersisted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-issuance-cancelled");

        var store = new PendingEmailChangeStore(
            fixture.Db, TimeProvider.System);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.ReplaceForAccountAsync(
                CreateRequest(user),
                user.SecurityStamp!,
                cancellation.Token));

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));
    }
}
