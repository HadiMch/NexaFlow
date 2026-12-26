using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRetryLifecycleTests
{
    [Fact]
    public async Task RetryReceivesNewLease_AndRejectsPreviousWorker()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var first = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(first);

        var now =
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(5);

        Assert.True(await test.CreateFailure(now)
            .FailAsync(item.Id, first.LeaseId, permanent: false));

        var pending = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            pending.Status);

        Assert.Null(await test.CreateService(
                now: pending.NextAttemptAt.AddSeconds(-1))
            .ClaimNextAsync());

        var second = await test.CreateService(
                now: pending.NextAttemptAt)
            .ClaimNextAsync();

        Assert.NotNull(second);

        Assert.Equal(item.Id, second.DeliveryId);
        Assert.Equal(2, second.AttemptCount);
        Assert.NotEqual(first.LeaseId, second.LeaseId);

        now = pending.NextAttemptAt.AddSeconds(1);

        var before = await test.ReloadAsync(item.Id);

        Assert.False(await test.CreateCompletion(now)
            .CompleteAsync(item.Id, first.LeaseId));

        Assert.False(await test.CreateFailure(now)
            .FailAsync(item.Id, first.LeaseId, permanent: false));

        Assert.False(await test.CreateFailure(now)
            .FailAsync(item.Id, first.LeaseId, permanent: true));

        var unchanged = await test.ReloadAsync(item.Id);

        Assert.Equal(before.ConcurrencyStamp,
            unchanged.ConcurrencyStamp);

        Assert.Equal(second.LeaseId, unchanged.LeaseId);
        Assert.Equal(2, unchanged.AttemptCount);
        Assert.Equal(item.ProtectedToken, unchanged.ProtectedToken);

        Assert.True(await test.CreateCompletion(now)
            .CompleteAsync(item.Id, second.LeaseId));

        var delivered = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            delivered.Status);

        Assert.Equal(2, delivered.AttemptCount);
        Assert.Null(delivered.ProtectedToken);
        Assert.Null(delivered.LeaseId);
    }
}
