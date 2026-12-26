using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryMaintenanceSafeguardTests
{
    [Theory]
    [InlineData("recovery")]
    [InlineData("reconciliation")]
    public async Task ActiveTransaction_IsRejected(string operation)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await using var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync(test, operation));

        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData("recovery")]
    [InlineData("reconciliation")]
    public async Task UnsavedChanges_AreRejected(string operation)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var tracked = await test.Fixture.Db
            .AccountRegistrationDeliveries
            .SingleAsync(delivery => delivery.Id == item.Id);

        tracked.NextAttemptAt = tracked.NextAttemptAt.AddSeconds(1);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ExecuteAsync(test, operation));

        test.Fixture.Db.ChangeTracker.Clear();

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Theory]
    [InlineData("recovery")]
    [InlineData("reconciliation")]
    public async Task CancelledOperation_IsRejected(string operation)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ExecuteAsync(test, operation, cancellation.Token));
    }

    private static Task<int> ExecuteAsync(
        AccountRegistrationDeliveryClaimTestHelper test,
        string operation,
        CancellationToken ct = default)
    {
        return operation == "recovery"
            ? test.CreateRecovery().RecoverExpiredAsync(ct)
            : test.CreateReconciliation().ReconcileAsync(ct);
    }
}
