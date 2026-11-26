using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationFinalizationCancellationTests
{
    [Fact]
    public async Task ShutdownAfterSuccessfulSend_StillRecordsDelivery()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var cancellation =
            new CancellationTokenSource();

        var sender = new SuccessfulCancellingSender(
            cancellation);

        var processor = CreateProcessor(test, sender);

        var result = await processor.ProcessNextAsync(
            cancellation.Token);

        Assert.True(cancellation.IsCancellationRequested);

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.Delivered,
            result);

        Assert.Equal(1, sender.Calls);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.NotNull(stored.DeliveredAt);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.NoNotification,
            await processor.ProcessNextAsync());

        Assert.Equal(1, sender.Calls);
    }

    private sealed class SuccessfulCancellingSender(
        CancellationTokenSource cancellation) : IEmailSender
    {
        public int Calls { get; private set; }

        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Calls++;

            cancellation.Cancel();

            return Task.CompletedTask;
        }
    }
}
