using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRecoveryTests
{
    [Fact]
    public async Task ExpiredLease_IsRecoveredAndScheduledForRetry()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var processing = await test.ReloadAsync(item.Id);

        var now = claim.LeaseExpiresAt;

        Assert.Equal(1, await test.CreateRecovery(now)
            .RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(now.AddSeconds(30), stored.NextAttemptAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(processing.LastAttemptAt, stored.LastAttemptAt);

        Assert.NotEqual(processing.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);

        Assert.False(await test.CreateCompletion(now)
            .CompleteAsync(item.Id, claim.LeaseId));

        Assert.False(await test.CreateFailure(now)
            .FailAsync(item.Id, claim.LeaseId, false));

        Assert.Equal(0, await test.CreateRecovery(now)
            .RecoverExpiredAsync());

        var nextClaim = await test.CreateService(
                now: stored.NextAttemptAt)
            .ClaimNextAsync();

        Assert.NotNull(nextClaim);
        Assert.Equal(item.Id, nextClaim.DeliveryId);
        Assert.Equal(2, nextClaim.AttemptCount);
        Assert.NotEqual(claim.LeaseId, nextClaim.LeaseId);
    }

    [Fact]
    public async Task ActiveLease_IsNotRecovered()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var before = await test.ReloadAsync(item.Id);

        Assert.Equal(0, await test.CreateRecovery(
                claim.LeaseExpiresAt.AddSeconds(-1))
            .RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(before.Status, stored.Status);
        Assert.Equal(before.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(before.LeaseId, stored.LeaseId);
        Assert.Equal(before.ProtectedToken, stored.ProtectedToken);
    }

    [Fact]
    public async Task MaximumAttempts_ProducesTerminalFailure()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts - 1);

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var now = claim.LeaseExpiresAt;

        Assert.Equal(1, await test.CreateRecovery(now)
            .RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(now, stored.FailedAt);
        Assert.Equal(test.Settings.MaxAttempts, stored.AttemptCount);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }
}
