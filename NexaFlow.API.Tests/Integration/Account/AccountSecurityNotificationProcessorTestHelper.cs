using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountSecurityNotificationProcessorTestHelper
{
    public static AccountSecurityNotificationProcessor CreateProcessor(
        AccountSecurityNotificationClaimTestHelper test,
        IEmailSender? sender = null,
        NexaFlow.API.Data.AppDbContext? db = null,
        TimeProvider? timeProvider = null)
    {
        db ??= test.Fixture.Db;

        var clock = timeProvider ?? new FixedClock(new DateTimeOffset(
            AccountSecurityNotificationClaimTestHelper.Now));

        var options =
            Microsoft.Extensions.Options.Options.Create(test.Settings);

        var leases =
            new AccountSecurityNotificationLeaseService(db, clock);

        return new(
            new AccountSecurityNotificationClaimService(
                db, clock, options),
            leases,
            new AccountSecurityNotificationCompletionService(
                db, clock, leases),
            new AccountSecurityNotificationFailureService(
                db,
                clock,
                leases,
                new AccountSecurityNotificationRetryDelayCalculator(options),
                options),
            new AccountSecurityNotificationMessageFactory(),
            sender ?? test.Fixture.EmailSender,
            clock,
            NullLogger<AccountSecurityNotificationProcessor>.Instance,
            db);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
