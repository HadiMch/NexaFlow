using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentRegistration_CreatesOnlyOneAccount(
        bool differentEmailCasing)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        using var firstScope = test.CreateIndependentScope();
        using var secondScope = test.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var firstRequest = test.CreateRequest();
        var secondRequest = test.CreateRequest();

        if (differentEmailCasing)
        {
            secondRequest.Email =
                secondRequest.Email.ToUpperInvariant();
        }

        secondRequest.Password =
            "Different-synthetic-registration-password-456!";

        secondRequest.ConfirmPassword =
            secondRequest.Password;

        secondRequest.WorkspaceName =
            "Second registration workspace";

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<AccountRegistrationSubmissionStatus> SubmitAsync(
            AccountRegistrationSubmissionService service,
            NexaFlow.API.DTOs.Auth.RegisterRequestDto request)
        {
            await start.Task.WaitAsync(timeout.Token);

            return await service.SubmitAsync(
                request, timeout.Token);
        }

        var firstTask = SubmitAsync(
            test.CreateService(firstScope),
            firstRequest);

        var secondTask = SubmitAsync(
            test.CreateService(secondScope),
            secondRequest);

        start.SetResult();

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

        var firstPasswordMatches =
            await test.Users.CheckPasswordAsync(
                user, firstRequest.Password);

        var secondPasswordMatches =
            await test.Users.CheckPasswordAsync(
                user, secondRequest.Password);

        Assert.NotEqual(
            firstPasswordMatches,
            secondPasswordMatches);

        var registration = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            firstPasswordMatches
                ? firstRequest.WorkspaceName
                : secondRequest.WorkspaceName,
            registration.WorkspaceName);

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(item =>
                item.RegistrationId == registration.Id));

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());
    }
}
