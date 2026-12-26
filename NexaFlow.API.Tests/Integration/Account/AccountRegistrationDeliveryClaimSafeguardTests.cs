using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimSafeguardTests
{
    [Fact]
    public async Task MaximumAttempts_IsNotClaimed()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts);

        Assert.Null(await test.CreateService().ClaimNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task LastAllowedAttempt_IsClaimed()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.MaxAttempts = 3;

        var item = await test.SeedAsync(attempts: 2);

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.DeliveryId);
        Assert.Equal(3, claim.AttemptCount);

        Assert.Equal(
            3,
            (await test.ReloadAsync(item.Id)).AttemptCount);

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Fact]
    public async Task CancelledOperation_DoesNotModifyDelivery()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => test.CreateService().ClaimNextAsync(
                cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task ActiveTransaction_IsRejected()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        await using (var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => test.CreateService().ClaimNextAsync());

            await transaction.RollbackAsync();
        }

        Assert.Equal(item.ConcurrencyStamp,
            (await test.ReloadAsync(item.Id)).ConcurrencyStamp);
    }

    [Fact]
    public async Task UnsavedChanges_AreRejected()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var tracked = await test.Fixture.Db
            .AccountRegistrationDeliveries
            .SingleAsync(delivery => delivery.Id == item.Id);

        tracked.NextAttemptAt = tracked.NextAttemptAt.AddSeconds(1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => test.CreateService().ClaimNextAsync());

        test.Fixture.Db.ChangeTracker.Clear();

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }
}
