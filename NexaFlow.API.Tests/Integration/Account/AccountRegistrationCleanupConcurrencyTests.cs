using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupConcurrencyTests
{
    [Fact]
    public async Task ConcurrentCleanup_DeletesAccountOnlyOnce()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        var interceptor =
            new AccountRegistrationCleanupConcurrencyInterceptor();

        await using var first =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        await using var second =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var firstTask = test.CreateCleanup(now, first.Db)
            .DeleteEligibleAccountAsync(
                user.Id, timeout.Token);

        var secondTask = test.CreateCleanup(now, second.Db)
            .DeleteEligibleAccountAsync(
                user.Id, timeout.Token);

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

        Assert.Single(results, item => item);
        Assert.Single(results, item => !item);

        Assert.False(await test.Db.Users
            .AnyAsync(item => item.Id == user.Id));

        Assert.False(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.Id == confirmation.RequestId));

        Assert.False(await test.Db.AccountRegistrationDeliveries
            .AnyAsync(item =>
                item.RegistrationId == confirmation.RequestId));

        Assert.Null(first.Db.Database.CurrentTransaction);
        Assert.Null(second.Db.Database.CurrentTransaction);

        Assert.Empty(first.Db.ChangeTracker.Entries());
        Assert.Empty(second.Db.ChangeTracker.Entries());
    }
}
