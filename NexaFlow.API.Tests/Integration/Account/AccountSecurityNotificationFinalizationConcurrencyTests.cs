using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRecoveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationFinalizationConcurrencyTests
{
    [Theory]
    [InlineData("completion-failure")]
    [InlineData("completion-recovery")]
    [InlineData("failure-recovery")]
    public async Task CompetingTransitions_OnlyOneSucceeds(
        string scenario)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var recoveryRace = scenario != "completion-failure";

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: recoveryRace);

        var leaseId = item.LeaseId!.Value;

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var firstDb = first.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = second.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        var now = AccountSecurityNotificationClaimTestHelper.Now;

        var clock = new FixedClock(
            new DateTimeOffset(
                recoveryRace ? now.AddSeconds(-2) : now));

        var options =
            Microsoft.Extensions.Options.Options.Create(test.Settings);

        var completion =
            new AccountSecurityNotificationCompletionService(
                firstDb,
                clock,
                new AccountSecurityNotificationLeaseService(
                    firstDb, clock));

        var failureDb = scenario == "failure-recovery"
            ? firstDb
            : secondDb;

        var failure =
            new AccountSecurityNotificationFailureService(
                failureDb,
                clock,
                new AccountSecurityNotificationLeaseService(
                    failureDb, clock),
                new AccountSecurityNotificationRetryDelayCalculator(
                    options),
                options);

        var recovery = CreateService(test, secondDb);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 2);

        async Task<bool> RecoverAsync()
        {
            return await recovery.RecoverExpiredAsync(
                timeout.Token) == 1;
        }

        var firstTask = scenario == "failure-recovery"
            ? failure.MarkFailedAsync(
                item.Id, leaseId,
                cancellationToken: timeout.Token)
            : completion.MarkDeliveredAsync(
                item.Id, leaseId, timeout.Token);

        var secondTask = recoveryRace
            ? RecoverAsync()
            : failure.MarkFailedAsync(
                item.Id, leaseId,
                cancellationToken: timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, gate.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        var stored = await test.ReloadAsync(item.Id);

        var completed =
            scenario != "failure-recovery" && results[0];

        Assert.Equal(
            completed
                ? AccountSecurityNotificationStatus.Delivered
                : AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);

        Assert.NotEqual(
            item.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);

        if (completed)
        {
            Assert.Equal(clock.GetUtcNow().UtcDateTime,
                stored.DeliveredAt);
        }
        else
        {
            Assert.Null(stored.DeliveredAt);

            var transitionTime =
                recoveryRace && results[1]
                    ? now
                    : clock.GetUtcNow().UtcDateTime;

            Assert.Equal(
                transitionTime.AddSeconds(30),
                stored.NextAttemptAt);
        }

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());
    }
}
