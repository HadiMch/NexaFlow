using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimCancellationTests
{
    [Fact]
    public async Task CancellationBeforeUpdate_LeavesDeliveryUnchanged()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var interceptor =
            new AccountRegistrationDeliveryClaimInterceptor(1);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(test.Fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        using var cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                timeout.Token);

        var task = test.CreateService(db)
            .ClaimNextAsync(cancellation.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(1, interceptor.Arrivals);
            Assert.False(task.IsCompleted);

            cancellation.Cancel();
        }
        finally
        {
            cancellation.Cancel();

            try
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => task);
            }
            finally
            {
                interceptor.Release();
            }
        }

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(0, stored.AttemptCount);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.LastAttemptAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.DeliveryId);
    }
}
