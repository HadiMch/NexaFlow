using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountSecurityNotificationRecoveryTestHelper
{
    public static AccountSecurityNotificationRecoveryService CreateService(
        AccountSecurityNotificationClaimTestHelper test,
        AppDbContext? db = null)
    {
        db ??= test.Fixture.Db;

        var clock = new FixedClock(new DateTimeOffset(
            AccountSecurityNotificationClaimTestHelper.Now));

        var options =
            Microsoft.Extensions.Options.Options.Create(test.Settings);

        return new(
            db,
            clock,
            new AccountSecurityNotificationRetryDelayCalculator(options),
            options);
    }

    public static async Task EnsureRecoveryQueueIsolatedAsync(
        AccountSecurityNotificationClaimTestHelper test)
    {
        Assert.False(await test.Fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.Status ==
                    AccountSecurityNotificationStatus.Processing &&
                item.LeaseExpiresAt <=
                    AccountSecurityNotificationClaimTestHelper.Now));
    }

    internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
