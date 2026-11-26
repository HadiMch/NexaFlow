using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetReplacementConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentReplacement_OnlyOneCanCommit(
        bool existingRequest)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-deterministic-replacement");

        Guid? previousId = null;

        if (existingRequest)
        {
            var previous = CreateRequest(user);
            previousId = previous.Id;

            fixture.Db.PendingPasswordResets.Add(previous);
            await fixture.Db.SaveChangesAsync();
        }

        var firstRequest = CreateRequest(user);
        var secondRequest = CreateRequest(user);

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var firstStore = firstScope.ServiceProvider
            .GetRequiredService<PendingPasswordResetStore>();

        var secondStore = secondScope.ServiceProvider
            .GetRequiredService<PendingPasswordResetStore>();

        Assert.NotSame(firstDb, secondDb);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 2);

        var firstTask = firstStore.ReplaceAsync(
            firstRequest, timeout.Token);

        var secondTask = secondStore.ReplaceAsync(
            secondRequest, timeout.Token);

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

        var winner = results[0]
            ? firstRequest
            : secondRequest;

        var loser = results[0]
            ? secondRequest
            : firstRequest;

        var requests = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        var active = Assert.Single(requests, item =>
            item.ConsumedAt == null &&
            item.CancelledAt == null);

        Assert.Equal(winner.Id, active.Id);

        Assert.DoesNotContain(requests, item =>
            item.Id == loser.Id);

        if (previousId.HasValue)
        {
            var previous = Assert.Single(requests, item =>
                item.Id == previousId.Value);

            Assert.NotNull(previous.CancelledAt);
            Assert.Null(previous.ConsumedAt);
        }

        Assert.Equal(existingRequest ? 2 : 1, requests.Count);

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);

        var rejectedDb = results[0] ? secondDb : firstDb;

        Assert.Empty(rejectedDb.ChangeTracker.Entries());
    }
}
