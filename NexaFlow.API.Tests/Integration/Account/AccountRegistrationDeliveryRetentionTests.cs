using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRetentionTests
{
    [Theory]
    [InlineData(AccountRegistrationDeliveryStatus.Delivered)]
    [InlineData(AccountRegistrationDeliveryStatus.Failed)]
    [InlineData(AccountRegistrationDeliveryStatus.Cancelled)]
    public async Task ExpiredTerminalDelivery_IsDeleted(
        AccountRegistrationDeliveryStatus status)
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

        var cutoff = now.AddDays(
            test.Settings.TerminalRetentionDays);

        Assert.Equal(0, await test.CreateRetention(
                cutoff.AddSeconds(-1))
            .DeleteExpiredAsync());

        Assert.Equal(1, await test.CreateRetention(cutoff)
            .DeleteExpiredAsync());

        Assert.False(await test.Fixture.Db
            .AccountRegistrationDeliveries
            .AsNoTracking()
            .AnyAsync(value => value.Id == item.Id));

        Assert.True(await test.Fixture.Db
            .PendingAccountRegistrations
            .AsNoTracking()
            .AnyAsync(value => value.Id == item.RegistrationId));

        Assert.Equal(0, await test.CreateRetention(cutoff)
            .DeleteExpiredAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NonTerminalDelivery_IsNeverDeleted(
        bool processing)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        if (processing)
        {
            Assert.NotNull(await test.CreateService()
                .ClaimNextAsync());
        }

        var before = await test.ReloadAsync(item.Id);

        var now = AccountRegistrationDeliveryClaimTestHelper.Now
            .AddDays(test.Settings.TerminalRetentionDays + 1);

        Assert.Equal(0, await test.CreateRetention(now)
            .DeleteExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(before.Status, stored.Status);
        Assert.Equal(before.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(before.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(before.LeaseId, stored.LeaseId);
    }
}
