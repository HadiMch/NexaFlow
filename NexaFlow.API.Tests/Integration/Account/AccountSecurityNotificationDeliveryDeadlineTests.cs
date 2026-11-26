using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationDeliveryDeadlineTests
{
    [Fact]
    public async Task InsufficientLeaseBudget_DoesNotSendEmail()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.LeaseDurationSeconds = 30;

        var item = await test.SeedAsync();

        var result = await CreateProcessor(test).ProcessNextAsync();

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.DeliveryFailed,
            result);

        Assert.Empty(test.Fixture.EmailSender.Messages);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
    }

    [Fact]
    public async Task DeliveryDeadline_CancelsSenderAndSchedulesRetry()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.LeaseDurationSeconds = 31;

        var item = await test.SeedAsync();

        var sender = new BlockingSender();

        using var safetyTimeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var result = await CreateProcessor(test, sender)
            .ProcessNextAsync(safetyTimeout.Token);

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.DeliveryFailed,
            result);

        Assert.Equal(1, sender.Calls);
        Assert.True(sender.CancellationObserved);
        Assert.False(safetyTimeout.IsCancellationRequested);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now.AddSeconds(30),
            stored.NextAttemptAt);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    private sealed class BlockingSender : IEmailSender
    {
        public int Calls { get; private set; }

        public bool CancellationObserved { get; private set; }

        public async Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            Calls++;

            try
            {
                await Task.Delay(
                    Timeout.InfiniteTimeSpan,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                CancellationObserved = true;
                throw;
            }
        }
    }
}
