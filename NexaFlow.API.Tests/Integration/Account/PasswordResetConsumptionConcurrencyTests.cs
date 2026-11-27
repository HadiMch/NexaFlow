using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConsumptionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentConsumption_OnlyOneTransactionSucceeds()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-consume-concurrent");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        fixture.Db.PendingPasswordResets.Add(request);
        await fixture.Db.SaveChangesAsync();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;
        var gate = interceptor.Arm(2);

        async Task<bool> ConsumeAsync()
        {
            using var scope = fixture.CreateIndependentScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var consumer = new PasswordResetRequestConsumer(
                db,
                TimeProvider.System);

            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    timeout.Token);

            var consumed = await consumer.ConsumeAsync(
                request,
                timeout.Token);

            await transaction.CommitAsync(timeout.Token);

            return consumed;
        }

        var first = ConsumeAsync();
        var second = ConsumeAsync();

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

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.NotEqual(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }
}
