using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorConcurrencyTests
{
    [Fact]
    public async Task ConcurrentSubmissions_SendOnlyOneEmail()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-concurrency");

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(2);

        var first = ProcessAsync(
            fixture,
            user.Email!,
            cancellationToken: timeout.Token);

        var second = ProcessAsync(
            fixture,
            user.Email!,
            cancellationToken: timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, gate.Arrivals);
            Assert.False(first.IsCompleted);
            Assert.False(second.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(first, second);
        }

        var results = await Task.WhenAll(first, second);

        Assert.Single(results, result =>
            result == PasswordResetProcessingResult.EmailSent);

        Assert.Single(results, result =>
            result == PasswordResetProcessingResult.Throttled);

        Assert.Single(fixture.EmailSender.Messages);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
    }
}
