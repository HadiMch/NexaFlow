using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountSecurityNotificationFailureTestHelper
{
    public static AccountSecurityNotificationFailureService CreateService(
        AccountSecurityNotificationClaimTestHelper test,
        AppDbContext? db = null)
    {
        db ??= test.Fixture.Db;

        var clock = new FixedClock(
            new DateTimeOffset(
                AccountSecurityNotificationClaimTestHelper.Now));

        var options =
            Microsoft.Extensions.Options.Options.Create(test.Settings);

        return new(
            db,
            clock,
            new AccountSecurityNotificationLeaseService(db, clock),
            new AccountSecurityNotificationRetryDelayCalculator(options),
            options);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
