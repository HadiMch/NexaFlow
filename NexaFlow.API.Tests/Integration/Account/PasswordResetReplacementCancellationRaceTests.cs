using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetReplacementCancellationRaceTests
{
    [Fact]
    public async Task ConcurrentCancellation_RejectsStaleReplacement()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-replacement-cancellation-race");

        var original = CreateRequest(user);

        fixture.Db.PendingPasswordResets.Add(original);
        await fixture.Db.SaveChangesAsync();

        var replacement = CreateRequest(user);

        using var replacementScope =
            fixture.CreateIndependentScope();

        var store = replacementScope.ServiceProvider
            .GetRequiredService<PendingPasswordResetStore>();

        var replacementDb = replacementScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var interceptor = fixture.PasswordResetConcurrency;

        var gate = interceptor.Arm(1);

        var replacementTask = store.ReplaceAsync(
            replacement, timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(replacementTask.IsCompleted);

            // Keep the replacement paused while cancelling independently.

            using var db = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>()
                    .UseNpgsql(fixture.Db.Database.GetConnectionString())
                    .Options);

            var independentCancellation =
                new PasswordResetCancellationService(
                    db, TimeProvider.System);

            Assert.True(await independentCancellation.CancelAsync(
                original.Id, user.Id, timeout.Token));
        }
        finally
        {
            interceptor.Disarm();

            await replacementTask;
        }

        Assert.False(await replacementTask);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(original.Id, stored.Id);
        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.Null(replacementDb.Database.CurrentTransaction);
        Assert.Empty(replacementDb.ChangeTracker.Entries());
    }
}
