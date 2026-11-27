using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationProcessorFailureTests
{
    [Theory]
    [InlineData(false, AccountSecurityNotificationType.EmailChanged)]
    [InlineData(true, AccountSecurityNotificationType.EmailChanged)]
    [InlineData(false, AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(true, AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(false, AccountSecurityNotificationType.PasswordReset)]
    [InlineData(true, AccountSecurityNotificationType.PasswordReset)]
    public async Task DeliveryFailure_SchedulesRetry(
        bool simulatedCancellation,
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
}
