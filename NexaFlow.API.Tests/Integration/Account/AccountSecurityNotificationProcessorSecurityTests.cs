using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationProcessorSecurityTests
{
    [Fact]
    public async Task PreCancelledOperation_DoesNotClaimNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateProcessor(test).ProcessNextAsync(
                cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Empty(test.Fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task CancellationDuringDelivery_LeavesLeaseForRecovery()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var cancellation = new CancellationTokenSource();

        var sender = new CancellingSender(cancellation);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateProcessor(test, sender)
                .ProcessNextAsync(cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Processing,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.LeaseId);
        Assert.NotNull(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    [Fact]
    public async Task UnexpectedSenderFailure_LeavesLeaseForRecovery()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateProcessor(test, new UnexpectedFailureSender())
                .ProcessNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Processing,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    [Fact]
    public async Task Processor_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var processor = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationProcessor>();

        Assert.Same(processor, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationProcessor>());

        Assert.NotSame(processor, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationProcessor>());
    }

    private sealed class CancellingSender(
        CancellationTokenSource cancellation) : IEmailSender
    {
        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            cancellation.Cancel();
            cancellationToken.ThrowIfCancellationRequested();

            return Task.CompletedTask;
        }
    }

    private sealed class UnexpectedFailureSender : IEmailSender
    {
        public Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException(
                "Simulated unexpected sender failure.");
        }
    }
}
