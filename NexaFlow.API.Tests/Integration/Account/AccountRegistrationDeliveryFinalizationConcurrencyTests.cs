using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryFinalizationConcurrencyTests
{
    [Theory]
    [InlineData("completion-completion")]
    [InlineData("failure-failure")]
    [InlineData("completion-failure")]
    public async Task ConcurrentFinalization_OnlyOneOperationSucceeds(
        string scenario)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var processing = await test.ReloadAsync(item.Id);

        var interceptor =
            new AccountRegistrationDeliveryClaimInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(test.Fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var now =
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(5);

        var firstTask = scenario == "failure-failure"
            ? test.CreateFailure(now, firstDb)
                .FailAsync(item.Id, claim.LeaseId, true, timeout.Token)
            : test.CreateCompletion(now, firstDb)
                .CompleteAsync(item.Id, claim.LeaseId, timeout.Token);

        var secondTask = scenario == "completion-completion"
            ? test.CreateCompletion(now, secondDb)
                .CompleteAsync(item.Id, claim.LeaseId, timeout.Token)
            : test.CreateFailure(now, secondDb)
                .FailAsync(item.Id, claim.LeaseId, true, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, interceptor.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        var stored = await test.ReloadAsync(item.Id);

        var completed = scenario != "failure-failure" &&
            (scenario == "completion-completion" || results[0]);

        Assert.Equal(
            completed
                ? AccountRegistrationDeliveryStatus.Delivered
                : AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.NotEqual(
            processing.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.CancelledAt);

        if (completed)
        {
            Assert.Equal(now, stored.DeliveredAt);
            Assert.Null(stored.FailedAt);
        }
        else
        {
            Assert.Equal(now, stored.FailedAt);
            Assert.Null(stored.DeliveredAt);
        }

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
    }
}
