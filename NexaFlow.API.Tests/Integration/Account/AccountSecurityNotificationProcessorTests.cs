using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationProcessorTests
{
    [Theory]
    [InlineData(AccountSecurityNotificationType.EmailChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordReset)]
    public async Task DueNotification_IsSentAndCompleted(
        AccountSecurityNotificationType type)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var affected = await test.Fixture.Db
            .AccountSecurityNotifications
            .Where(notification => notification.Id == item.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(notification => notification.Type, type));

        Assert.Equal(1, affected);

        var result = await CreateProcessor(test).ProcessNextAsync();

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.Delivered,
            result);

        var message = Assert.Single(
            test.Fixture.EmailSender.Messages);

        Assert.Equal(item.RecipientEmail, message.ToAddress);

        var expectedSubject = type ==
            AccountSecurityNotificationType.EmailChanged
                ? "email address"
                : "password";

        Assert.True(message.Subject.Contains(
            expectedSubject,
            StringComparison.OrdinalIgnoreCase));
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
    [InlineData(AccountSecurityNotificationType.EmailChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordReset)]
    public async Task RepeatedProcessing_DoesNotResendDeliveredNotification(
        AccountSecurityNotificationType type)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var affected = await test.Fixture.Db
            .AccountSecurityNotifications
            .Where(notification => notification.Id == item.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(notification => notification.Type, type));

        Assert.Equal(1, affected);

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
