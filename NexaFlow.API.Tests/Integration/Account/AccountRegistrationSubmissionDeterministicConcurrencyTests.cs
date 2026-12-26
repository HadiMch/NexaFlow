using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionDeterministicConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SimultaneousAccountInsertion_CreatesOneRegistration(
        bool differentCasing)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var interceptor =
            new AccountRegistrationSubmissionConcurrencyInterceptor();

        await using var first =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        await using var second =
            new AccountRegistrationSubmissionInterceptedScope(
                test, interceptor);

        var firstRequest = test.CreateRequest();
        var secondRequest = test.CreateRequest();

        if (differentCasing)
        {
            secondRequest.Email =
                secondRequest.Email.ToUpperInvariant();
        }

        secondRequest.Password =
            "Second-synthetic-registration-password-456!";

        secondRequest.ConfirmPassword = secondRequest.Password;
        secondRequest.WorkspaceName = "Second initial workspace";

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var firstTask = test.CreateService(
                first.Db, first.Users)
            .SubmitAsync(firstRequest, timeout.Token);

        var secondTask = test.CreateService(
                second.Db, second.Users)
            .SubmitAsync(secondRequest, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, interceptor.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);

            Assert.False(await test.Db.Users.AnyAsync(
                user => user.NormalizedEmail ==
                    test.Users.NormalizeEmail(test.Email)));
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(
            firstTask, secondTask);

        Assert.All(results, result =>
            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                result));

        var normalized = test.Users.NormalizeEmail(test.Email);

        var user = Assert.Single(
            await test.Db.Users
                .AsNoTracking()
                .Where(item =>
                    item.NormalizedEmail == normalized)
                .ToListAsync());

        Assert.False(user.EmailConfirmed);

        var firstMatches = await test.Users.CheckPasswordAsync(
            user, firstRequest.Password);

        var secondMatches = await test.Users.CheckPasswordAsync(
            user, secondRequest.Password);

        Assert.NotEqual(firstMatches, secondMatches);

        var registration = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            firstMatches
                ? firstRequest.WorkspaceName
                : secondRequest.WorkspaceName,
            registration.WorkspaceName);

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(item =>
                item.RegistrationId == registration.Id));

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(first.Db.Database.CurrentTransaction);
        Assert.Null(second.Db.Database.CurrentTransaction);

        Assert.Empty(first.Db.ChangeTracker.Entries());
        Assert.Empty(second.Db.ChangeTracker.Entries());
    }
}
