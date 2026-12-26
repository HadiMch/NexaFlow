using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimConcurrencyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ConcurrentWorkers_CannotClaimSameDelivery(
        int deliveryCount)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var items = new List<AccountRegistrationDelivery>();

        for (var index = 0; index < deliveryCount; index++)
        {
            items.Add(await test.SeedAsync(
                dueOffset: -10 + index));
        }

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

        var firstTask = test.CreateService(firstDb)
            .ClaimNextAsync(timeout.Token);

        var secondTask = test.CreateService(secondDb)
            .ClaimNextAsync(timeout.Token);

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

        var claims = results
            .OfType<AccountRegistrationDeliveryClaim>()
            .ToArray();

        Assert.Equal(deliveryCount, claims.Length);

        Assert.Equal(deliveryCount,
            claims.Select(claim => claim.DeliveryId)
                .Distinct().Count());

        Assert.Equal(deliveryCount,
            claims.Select(claim => claim.LeaseId)
                .Distinct().Count());

        Assert.Equal(2 - deliveryCount,
            results.Count(result => result is null));

        foreach (var item in items)
        {
            var claim = Assert.Single(claims,
                result => result.DeliveryId == item.Id);

            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Processing,
                stored.Status);

            Assert.Equal(item.RegistrationId, claim.RegistrationId);
            Assert.Equal(1, stored.AttemptCount);
            Assert.Equal(1, claim.AttemptCount);
            Assert.Equal(claim.LeaseId, stored.LeaseId);
            Assert.Equal(claim.LeaseExpiresAt, stored.LeaseExpiresAt);
            Assert.Equal(item.ProtectedToken, stored.ProtectedToken);

            Assert.NotEqual(Guid.Empty, claim.LeaseId);
            Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        }

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }
}
