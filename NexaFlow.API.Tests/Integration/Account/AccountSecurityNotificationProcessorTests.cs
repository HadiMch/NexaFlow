using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationProcessorTests
{
    [Fact]
    public async Task DueNotification_IsSentAndCompleted()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var result = await CreateProcessor(test).ProcessNextAsync();

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.Delivered,
            result);

        var message = Assert.Single(
            test.Fixture.EmailSender.Messages);

        Assert.Equal(item.RecipientEmail, message.ToAddress);

        Assert.Contains("email address", message.Subject);
        Assert.False(string.IsNullOrWhiteSpace(message.TextBody));
        Assert.False(string.IsNullOrWhiteSpace(message.HtmlBody));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.DeliveredAt);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
    }

    [Fact]
    public async Task EmptyQueue_DoesNotSendEmail()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.NoNotification,
            await CreateProcessor(test).ProcessNextAsync());

        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task FutureNotification_IsNotSent()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(dueOffset: 60);

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.NoNotification,
            await CreateProcessor(test).ProcessNextAsync());

        Assert.Empty(test.Fixture.EmailSender.Messages);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeliveryFailure_SchedulesRetry(
        bool simulatedCancellation)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        test.Fixture.EmailSender.FailDelivery =
            !simulatedCancellation;

        test.Fixture.EmailSender.CancelDelivery =
            simulatedCancellation;

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.DeliveryFailed,
            await CreateProcessor(test).ProcessNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now.AddSeconds(30),
            stored.NextAttemptAt);

        Assert.Empty(test.Fixture.EmailSender.Messages);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    [Fact]
    public async Task FinalAttemptFailure_BecomesTerminal()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts - 1);

        test.Fixture.EmailSender.FailDelivery = true;

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.DeliveryFailed,
            await CreateProcessor(test).ProcessNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(
            test.Settings.MaxAttempts,
            stored.AttemptCount);

        Assert.NotNull(stored.FailedAt);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task InvalidRecipient_BecomesPermanentFailure()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        await test.Fixture.Db.AccountSecurityNotifications
            .Where(n => n.Id == item.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    n => n.RecipientEmail,
                    "invalid-recipient"));

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.InvalidMessage,
            await CreateProcessor(test).ProcessNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.FailedAt);
        Assert.Null(stored.LeaseId);
        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task RepeatedProcessing_DoesNotResendDeliveredNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        await test.SeedAsync();

        var processor = CreateProcessor(test);

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.Delivered,
            await processor.ProcessNextAsync());

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.NoNotification,
            await processor.ProcessNextAsync());

        Assert.Single(test.Fixture.EmailSender.Messages);
    }
}
