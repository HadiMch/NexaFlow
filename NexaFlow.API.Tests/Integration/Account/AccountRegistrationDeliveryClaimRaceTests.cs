using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimRaceTests
{
    [Theory]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("security-stamp")]
    [InlineData("cancelled")]
    [InlineData("consumed")]
    [InlineData("expired")]
    public async Task EligibilityChangesBeforeUpdate_PreventClaim(
        string reason)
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

        var task = test.CreateService(db)
            .ClaimNextAsync(timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.False(task.IsCompleted);

            var registration = await test.Fixture.Db
                .PendingAccountRegistrations
                .Include(request => request.User)
                .SingleAsync(request =>
                    request.Id == item.RegistrationId,
                    timeout.Token);

            var now =
                AccountRegistrationDeliveryClaimTestHelper.Now;

            switch (reason)
            {
                case "confirmed":
                    registration.User.EmailConfirmed = true;
                    break;

                case "inactive":
                    registration.User.IsActive = false;
                    break;

                case "security-stamp":
                    registration.User.SecurityStamp =
                        Guid.NewGuid().ToString();
                    break;

                case "cancelled":
                    registration.CancelledAt = now;
                    break;

                case "consumed":
                    registration.ConsumedAt = now;
                    break;

                case "expired":
                    registration.ExpiresAt = now;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reason));
            }

            registration.ConcurrencyStamp = Guid.NewGuid();

            await test.Fixture.Db.SaveChangesAsync(timeout.Token);

            test.Fixture.Db.ChangeTracker.Clear();
        }
        finally
        {
            interceptor.Release();
            await task;
        }

        Assert.Null(await task);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(0, stored.AttemptCount);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.LastAttemptAt);

        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Null(db.Database.CurrentTransaction);
    }
}
