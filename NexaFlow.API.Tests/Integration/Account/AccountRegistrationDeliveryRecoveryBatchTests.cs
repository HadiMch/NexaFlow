using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRecoveryBatchTests
{
    [Fact]
    public async Task Recovery_RespectsBatchSizeAndLeaseOrdering()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.BatchSize = 2;

        var items = new List<AccountRegistrationDelivery>();

        for (var index = 0; index < 3; index++)
        {
            items.Add(await test.SeedAsync(
                dueOffset: -30 + index));
        }

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var claims = new List<Guid>();

        for (var index = 0; index < 3; index++)
        {
            var claim = await test.CreateService(
                    now: now.AddSeconds(index))
                .ClaimNextAsync();

            Assert.NotNull(claim);
            Assert.Equal(items[index].Id, claim.DeliveryId);

            claims.Add(claim.LeaseId);
        }

        var recoveryTime = now.AddMinutes(5);

        var recovery = test.CreateRecovery(recoveryTime);

        Assert.Equal(2, await recovery.RecoverExpiredAsync());

        for (var index = 0; index < 3; index++)
        {
            var stored = await test.ReloadAsync(items[index].Id);

            if (index < 2)
            {
                Assert.Equal(
                    AccountRegistrationDeliveryStatus.Pending,
                    stored.Status);

                Assert.Null(stored.LeaseId);
            }
            else
            {
                Assert.Equal(
                    AccountRegistrationDeliveryStatus.Processing,
                    stored.Status);

                Assert.Equal(claims[index], stored.LeaseId);
            }
        }

        Assert.Equal(1, await recovery.RecoverExpiredAsync());
        Assert.Equal(0, await recovery.RecoverExpiredAsync());

        foreach (var item in items)
        {
            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Pending,
                stored.Status);

            Assert.Equal(1, stored.AttemptCount);
            Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
            Assert.Null(stored.LeaseId);
        }
    }
}
