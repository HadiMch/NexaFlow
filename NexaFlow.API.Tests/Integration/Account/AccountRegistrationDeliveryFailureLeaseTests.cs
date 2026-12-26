using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryFailureLeaseTests
{
    [Theory]
    [InlineData("wrong-lease")]
    [InlineData("empty-lease")]
    [InlineData("wrong-delivery")]
    [InlineData("empty-delivery")]
    [InlineData("expired")]
    [InlineData("exact-expiry")]
    [InlineData("clock-backwards")]
    public async Task InvalidLease_CannotRecordFailure(string reason)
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

        var service = test.CreateFailure(now);

        Assert.False(await service.FailAsync(
            deliveryId, leaseId, permanent: false));

        Assert.False(await service.FailAsync(
            deliveryId, leaseId, permanent: true));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(before.Status, stored.Status);
        Assert.Equal(before.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(before.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(before.LeaseId, stored.LeaseId);
        Assert.Equal(before.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(before.AttemptCount, stored.AttemptCount);
        Assert.Equal(before.NextAttemptAt, stored.NextAttemptAt);

        Assert.Null(stored.FailedAt);
        Assert.Null(stored.DeliveredAt);
    }
}
