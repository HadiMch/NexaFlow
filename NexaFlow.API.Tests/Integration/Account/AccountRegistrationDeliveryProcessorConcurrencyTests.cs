using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorConcurrencyTests
{
    [Fact]
    public async Task ConcurrentProcessors_SendDeliveryOnlyOnce()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender();

        var interceptor =
            new AccountRegistrationDeliveryClaimInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(test.Queue.Fixture.Db.Database
                .GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var firstTask = test.CreateProcessor(sender, db: firstDb)
            .ProcessNextAsync(timeout.Token);

        var secondTask = test.CreateProcessor(sender, db: secondDb)
            .ProcessNextAsync(timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, interceptor.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);

            Assert.Empty(sender.Messages);
        }
        finally
        {
            interceptor.Release();
            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result =>
            result == AccountRegistrationDeliveryProcessingResult
                .Delivered);

        Assert.Single(results, result =>
            result == AccountRegistrationDeliveryProcessingResult
                .NoDelivery);

        Assert.Single(sender.Messages);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
    }
}
