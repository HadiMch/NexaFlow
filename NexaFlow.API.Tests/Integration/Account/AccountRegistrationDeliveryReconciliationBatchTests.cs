using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryReconciliationBatchTests
{
    [Fact]
    public async Task Reconciliation_RespectsBatchSizeAndCreationOrdering()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.BatchSize = 2;

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var items = new List<AccountRegistrationDelivery>();

        for (var index = 0; index < 3; index++)
        {
            items.Add(await test.SeedAsync(
                createdOffset: -600 + index,
                configure: (user, registration, delivery) =>
                    registration.ExpiresAt = now));
        }

        var service = test.CreateReconciliation();

        Assert.Equal(2, await service.ReconcileAsync());

        for (var index = 0; index < 3; index++)
        {
            var stored = await test.ReloadAsync(items[index].Id);

            if (index < 2)
            {
                Assert.Equal(
                    AccountRegistrationDeliveryStatus.Cancelled,
                    stored.Status);

                Assert.Null(stored.ProtectedToken);
                Assert.Equal(now, stored.CancelledAt);
            }
            else
            {
                Assert.Equal(
                    AccountRegistrationDeliveryStatus.Pending,
                    stored.Status);

                Assert.Equal(
                    items[index].ProtectedToken,
                    stored.ProtectedToken);
            }
        }

        Assert.Equal(1, await service.ReconcileAsync());
        Assert.Equal(0, await service.ReconcileAsync());

        foreach (var item in items)
        {
            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Cancelled,
                stored.Status);

            Assert.Null(stored.ProtectedToken);
            Assert.Equal(0, stored.AttemptCount);
        }
    }
}
