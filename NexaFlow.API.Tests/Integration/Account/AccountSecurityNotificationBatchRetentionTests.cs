using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRetentionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationBatchRetentionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Batch_CleansExpiredTerminalNotifications(
        bool includeDueNotification)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();
        await EnsureQueueIsolatedAsync(test);

        await AccountSecurityNotificationRecoveryTestHelper
            .EnsureRecoveryQueueIsolatedAsync(test);

        var expired = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 40);

        var recent = await SeedAsync(
            test, AccountSecurityNotificationStatus.Failed, 5);

        var pending = await test.SeedAsync(dueOffset: 60);

        if (includeDueNotification)
        {
            await test.SeedAsync();
        }

        await using var provider =
            AccountSecurityNotificationBatchTestHelper
                .CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(
            includeDueNotification ? 1 : 0,
            await batch.ProcessBatchAsync());

        Assert.False(await ExistsAsync(test, expired.Id));
        Assert.True(await ExistsAsync(test, recent.Id));
        Assert.True(await ExistsAsync(test, pending.Id));

        Assert.Equal(
            includeDueNotification ? 1 : 0,
            test.Fixture.EmailSender.Messages.Count);
    }
}
