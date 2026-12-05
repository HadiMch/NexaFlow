using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimStateTests
{
    [Theory]
    [InlineData(AccountRegistrationDeliveryStatus.Processing, false)]
    [InlineData(AccountRegistrationDeliveryStatus.Processing, true)]
    [InlineData(AccountRegistrationDeliveryStatus.Delivered, false)]
    [InlineData(AccountRegistrationDeliveryStatus.Failed, false)]
    [InlineData(AccountRegistrationDeliveryStatus.Cancelled, false)]
    public async Task NonPendingDelivery_IsNotClaimed(
        AccountRegistrationDeliveryStatus status,
        bool expiredLease)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            attempts: 1,
            configure: (user, registration, delivery) =>
            {
                delivery.Status = status;

                if (status == AccountRegistrationDeliveryStatus.Processing)
                {
                    delivery.LeaseId = Guid.NewGuid();

                    delivery.LeaseExpiresAt = expiredLease
                        ? now.AddSeconds(-1)
                        : now.AddMinutes(3);

                    return;
                }

                delivery.ProtectedToken = null;

                switch (status)
                {
                    case AccountRegistrationDeliveryStatus.Delivered:
                        delivery.DeliveredAt = now;
                        break;

                    case AccountRegistrationDeliveryStatus.Failed:
                        delivery.FailedAt = now;
                        break;

                    case AccountRegistrationDeliveryStatus.Cancelled:
                        delivery.CancelledAt = now;
                        break;
                }
            });

        Assert.Null(await test.CreateService().ClaimNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(item.DeliveredAt, stored.DeliveredAt);
        Assert.Equal(item.FailedAt, stored.FailedAt);
        Assert.Equal(item.CancelledAt, stored.CancelledAt);
    }
}
