using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountSecurityNotificationRetentionTestHelper
{
    public static AccountSecurityNotificationRetentionService
        CreateService(AccountSecurityNotificationClaimTestHelper test)
    {
        return new(
            test.Fixture.Db,
            new FixedClock(new DateTimeOffset(
                AccountSecurityNotificationClaimTestHelper.Now)),
            Microsoft.Extensions.Options.Options.Create(test.Settings));
    }

    public static async Task EnsureQueueIsolatedAsync(
        AccountSecurityNotificationClaimTestHelper test)
    {
        var now = AccountSecurityNotificationClaimTestHelper.Now;

        var deliveredCutoff =
            now.AddDays(-test.Settings.DeliveredRetentionDays);

        var failedCutoff =
            now.AddDays(-test.Settings.FailedRetentionDays);

        Assert.False(await test.Fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                (item.Status ==
                    AccountSecurityNotificationStatus.Delivered &&
                 item.DeliveredAt <= deliveredCutoff) ||
                (item.Status ==
                    AccountSecurityNotificationStatus.Failed &&
                 item.FailedAt <= failedCutoff)));
    }

    public static async Task<AccountSecurityNotification> SeedAsync(
        AccountSecurityNotificationClaimTestHelper test,
        AccountSecurityNotificationStatus status,
        int ageDays,
        int offsetSeconds = 0)
    {
        var item = await test.SeedAsync(status, attempts: 1);

        var timestamp =
            AccountSecurityNotificationClaimTestHelper.Now
                .AddDays(-ageDays)
                .AddSeconds(offsetSeconds);

        item.CreatedAt = timestamp.AddHours(-2);
        item.NextAttemptAt = timestamp.AddHours(-1);
        item.LastAttemptAt = timestamp.AddHours(-1);

        if (status == AccountSecurityNotificationStatus.Delivered)
        {
            item.DeliveredAt = timestamp;
        }

        if (status == AccountSecurityNotificationStatus.Failed)
        {
            item.FailedAt = timestamp;
        }

        test.Fixture.Db.AccountSecurityNotifications.Update(item);

        await test.Fixture.Db.SaveChangesAsync();

        test.Fixture.Db.ChangeTracker.Clear();

        return item;
    }

    public static Task<bool> ExistsAsync(
        AccountSecurityNotificationClaimTestHelper test,
        Guid id)
    {
        return test.Fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.Id == id);
    }

    private sealed class FixedClock(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
