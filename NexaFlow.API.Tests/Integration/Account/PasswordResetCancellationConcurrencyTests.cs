using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetCancellationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentCancellation_OnlyOneSucceeds()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-concurrent-cancellation");

        var request = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var first = firstScope.ServiceProvider
            .GetRequiredService<PasswordResetCancellationService>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<PasswordResetCancellationService>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(2);

        var firstTask = first.CancelAsync(
            request.Id, user.Id, timeout.Token);

        var secondTask = second.CancelAsync(
            request.Id, user.Id, timeout.Token);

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

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.NotEqual(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }
}
