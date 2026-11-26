using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationBatchTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationBatchTests
{
    [Fact]
    public async Task Batch_RespectsConfiguredLimit()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.BatchSize = 2;

        var first = await test.SeedAsync(dueOffset: -30);
        var second = await test.SeedAsync(dueOffset: -20);
        var third = await test.SeedAsync(dueOffset: -10);

        await using var provider = CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(2, await batch.ProcessBatchAsync());

        Assert.Equal(2, test.Fixture.EmailSender.Messages.Count);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            (await test.ReloadAsync(first.Id)).Status);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            (await test.ReloadAsync(second.Id)).Status);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            (await test.ReloadAsync(third.Id)).Status);

        Assert.Equal(1, await batch.ProcessBatchAsync());
        Assert.Equal(0, await batch.ProcessBatchAsync());

        Assert.Equal(3, test.Fixture.EmailSender.Messages.Count);
    }

    [Fact]
    public async Task EmptyBatch_DoesNotSendMessages()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        await using var provider = CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(0, await batch.ProcessBatchAsync());
        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task Batch_RecoversExpiredLeaseBeforeDelivery()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        await AccountSecurityNotificationRecoveryTestHelper
            .EnsureRecoveryQueueIsolatedAsync(test);

        var expired = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: true);

        var due = await test.SeedAsync();

        await using var provider = CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(1, await batch.ProcessBatchAsync());

        var recovered = await test.ReloadAsync(expired.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            recovered.Status);

        Assert.Equal(1, recovered.AttemptCount);
        Assert.Null(recovered.LeaseId);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now.AddSeconds(30),
            recovered.NextAttemptAt);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            (await test.ReloadAsync(due.Id)).Status);

        Assert.Equal(
            due.RecipientEmail,
            Assert.Single(test.Fixture.EmailSender.Messages).ToAddress);
    }

    [Fact]
    public async Task FailedDeliveries_DoNotStopBatch()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var first = await test.SeedAsync();
        var second = await test.SeedAsync();

        test.Fixture.EmailSender.FailDelivery = true;

        await using var provider = CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        Assert.Equal(2, await batch.ProcessBatchAsync());

        foreach (var item in new[] { first, second })
        {
            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(
                AccountSecurityNotificationStatus.Pending,
                stored.Status);

            Assert.Equal(1, stored.AttemptCount);
            Assert.Null(stored.LeaseId);

            Assert.Equal(
                AccountSecurityNotificationClaimTestHelper.Now.AddSeconds(30),
                stored.NextAttemptAt);
        }

        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task CancelledBatch_DoesNotProcessNotifications()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        await using var provider = CreateProvider(test);

        var batch = provider.GetRequiredService<
            AccountSecurityNotificationBatchProcessor>();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => batch.ProcessBatchAsync(cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Empty(test.Fixture.EmailSender.Messages);
    }
}
