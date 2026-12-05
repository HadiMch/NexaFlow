using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryCompletionTests
{
    [Fact]
    public async Task OwnedLease_CompletesAndRemovesProtectedToken()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var processing = await test.ReloadAsync(item.Id);

        var now =
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(5);

        Assert.True(await test.CreateCompletion(now)
            .CompleteAsync(item.Id, claim.LeaseId));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Equal(now, stored.DeliveredAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Equal(processing.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(processing.NextAttemptAt, stored.NextAttemptAt);

        Assert.NotEqual(
            processing.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);

        Assert.False(await test.CreateCompletion(now)
            .CompleteAsync(item.Id, claim.LeaseId));

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Theory]
    [InlineData("wrong-lease")]
    [InlineData("empty-lease")]
    [InlineData("wrong-delivery")]
    [InlineData("empty-delivery")]
    [InlineData("expired")]
    [InlineData("exact-expiry")]
    [InlineData("clock-backwards")]
    public async Task InvalidLease_CannotCompleteDelivery(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var before = await test.ReloadAsync(item.Id);

        var deliveryId = item.Id;
        var leaseId = claim.LeaseId;
        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        switch (reason)
        {
            case "wrong-lease":
                leaseId = Guid.NewGuid();
                break;

            case "empty-lease":
                leaseId = Guid.Empty;
                break;

            case "wrong-delivery":
                deliveryId = Guid.NewGuid();
                break;

            case "empty-delivery":
                deliveryId = Guid.Empty;
                break;

            case "expired":
                now = claim.LeaseExpiresAt.AddSeconds(1);
                break;

            case "exact-expiry":
                now = claim.LeaseExpiresAt;
                break;

            case "clock-backwards":
                now = now.AddSeconds(-1);
                break;
        }

        Assert.False(await test.CreateCompletion(now)
            .CompleteAsync(deliveryId, leaseId));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(before.Status, stored.Status);
        Assert.Equal(before.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(before.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(before.LeaseId, stored.LeaseId);
        Assert.Equal(before.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(before.AttemptCount, stored.AttemptCount);

        Assert.Null(stored.DeliveredAt);
    }
}
