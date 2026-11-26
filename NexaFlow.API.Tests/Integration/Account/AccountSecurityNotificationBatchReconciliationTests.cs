using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationBatchReconciliationTests
{
    [Fact]
    public async Task Batch_ReconcilesExhaustedAndDeliversEligibleNotifications()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.MaxAttempts = 3;

        await test.EnsureQueueIsolatedAsync();

        await AccountSecurityNotificationReconciliationTests
            .EnsureIsolatedAsync(test);

        await AccountSecurityNotificationRecoveryTestHelper
            .EnsureRecoveryQueueIsolatedAsync(test);

        await AccountSecurityNotificationRetentionTestHelper
            .EnsureQueueIsolatedAsync(test);

        var exhausted = await test.SeedAsync(attempts: 3);
        var eligible = await test.SeedAsync(attempts: 2);

        await using var provider =
            AccountSecurityNotificationBatchTestHelper
                .CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(1, await batch.ProcessBatchAsync());

        var failed = await test.ReloadAsync(exhausted.Id);
        var delivered = await test.ReloadAsync(eligible.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            failed.Status);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            delivered.Status);

        Assert.Equal(3, failed.AttemptCount);
        Assert.Equal(3, delivered.AttemptCount);

        Assert.NotNull(failed.FailedAt);
        Assert.NotNull(delivered.DeliveredAt);

        Assert.Equal(
            eligible.RecipientEmail,
            Assert.Single(test.Fixture.EmailSender.Messages).ToAddress);
    }
}
