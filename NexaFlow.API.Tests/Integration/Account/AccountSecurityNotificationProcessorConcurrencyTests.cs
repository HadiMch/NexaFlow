using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationProcessorConcurrencyTests
{
    [Fact]
    public async Task ConcurrentProcessors_SendNotificationOnlyOnce()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var firstDb = first.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = second.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 2);

        var firstTask = CreateProcessor(test, db: firstDb)
            .ProcessNextAsync(timeout.Token);

        var secondTask = CreateProcessor(test, db: secondDb)
            .ProcessNextAsync(timeout.Token);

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

        Assert.Single(results, result =>
            result == AccountSecurityNotificationProcessingResult.Delivered);

        Assert.Single(results, result =>
            result == AccountSecurityNotificationProcessingResult.NoNotification);

        var message = Assert.Single(
            test.Fixture.EmailSender.Messages);

        Assert.Equal(item.RecipientEmail, message.ToAddress);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LeaseLostDuringDelivery_PreventsFinalization(
        bool deliveryFails)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var replacementLease = Guid.NewGuid();
        var replacementStamp = Guid.NewGuid();

        var sender = new LeaseReplacingSender(
            test.Fixture.Db,
            item.Id,
            replacementLease,
            replacementStamp,
            deliveryFails);

        var result = await CreateProcessor(test, sender)
            .ProcessNextAsync();

        Assert.Equal(
            AccountSecurityNotificationProcessingResult.LeaseLost,
            result);

        Assert.Equal(1, sender.Calls);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Processing,
            stored.Status);

        Assert.Equal(replacementLease, stored.LeaseId);
        Assert.Equal(replacementStamp, stored.ConcurrencyStamp);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    private sealed class LeaseReplacingSender(
        AppDbContext db,
        Guid notificationId,
        Guid replacementLease,
        Guid replacementStamp,
        bool deliveryFails) : IEmailSender
    {
        public int Calls { get; private set; }

        public async Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            Calls++;

            var affected = await db.AccountSecurityNotifications
                .Where(item => item.Id == notificationId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.LeaseId,
                            (Guid?)replacementLease)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            replacementStamp),
                    cancellationToken);

            Assert.Equal(1, affected);

            if (deliveryFails)
            {
                throw new EmailDeliveryException();
            }
        }
    }
}
