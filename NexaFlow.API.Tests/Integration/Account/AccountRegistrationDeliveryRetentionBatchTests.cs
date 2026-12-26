using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRetentionBatchTests
{
    [Fact]
    public async Task Retention_RespectsBatchSizeAndOrdering()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.BatchSize = 2;

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var ids = new List<Guid>();

        for (var index = 0; index < 3; index++)
        {
            var item = await test.SeedAsync(
                createdOffset: -600 + index,
                configure: (user, registration, delivery) =>
                {
                    delivery.Status =
                        AccountRegistrationDeliveryStatus.Cancelled;

                    delivery.CancelledAt = now;
                    delivery.ProtectedToken = null;
                });

            ids.Add(item.Id);
        }

        var retention = test.CreateRetention(
            now.AddDays(test.Settings.TerminalRetentionDays));

        Assert.Equal(2, await retention.DeleteExpiredAsync());

        var remaining = await test.Fixture.Db
            .AccountRegistrationDeliveries
            .AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .Select(item => item.Id)
            .ToListAsync();

        Assert.Equal(ids[2], Assert.Single(remaining));

        Assert.Equal(1, await retention.DeleteExpiredAsync());
        Assert.Equal(0, await retention.DeleteExpiredAsync());
    }
}
