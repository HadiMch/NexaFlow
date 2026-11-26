using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetThrottlingConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentRequests_OnlyOneIsAccepted(
        bool expiredRequestExists)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-concurrent-throttle");

        if (expiredRequestExists)
        {
            fixture.Db.PendingPasswordResets.Add(
                CreateRequest(user, DateTime.UtcNow.AddHours(-1)));

            await fixture.Db.SaveChangesAsync();
        }

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<PendingPasswordResetStore>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<PendingPasswordResetStore>();

        var firstRequest = CreateRequest(user);
        var secondRequest = CreateRequest(user);

        var cooldown = TimeSpan.FromMinutes(2);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(2);

        var firstTask = first.TryCreateAsync(
            firstRequest, cooldown, timeout.Token);

        var secondTask = second.TryCreateAsync(
            secondRequest, cooldown, timeout.Token);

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

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        var active = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.ConsumedAt == null &&
                item.CancelledAt == null);

        var winner = results[0] ? firstRequest : secondRequest;
        var loser = results[0] ? secondRequest : firstRequest;

        Assert.Equal(winner.Id, active.Id);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AnyAsync(item => item.Id == loser.Id));

        Assert.Equal(
            expiredRequestExists ? 2 : 1,
            await fixture.Db.PendingPasswordResets
                .CountAsync(item => item.UserId == user.Id));
    }
}
