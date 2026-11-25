using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeDeterministicConcurrencyTests
{
    [Fact]
    public async Task BothTransactionsReadValidRequest_OnlyOneCanCommit()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deterministic-confirmation");

        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var firstScope =
            fixture.CreateIndependentScope();

        using var secondScope =
            fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var interceptor =
            fixture.EmailChangeConcurrency;

        var gate = interceptor.Arm(
            expectedArrivals: 2);

        var firstTask = firstService.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken),
            timeout.Token);

        var secondTask = secondService.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                verification.Request.Id,
                verification.EncodedToken),
            timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(
                timeout.Token);

            Assert.Equal(2, gate.Arrivals);

            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(
                firstTask,
                secondTask);
        }

        var results = await Task.WhenAll(
            firstTask,
            secondTask);

        Assert.Single(
            results,
            result => result.Succeeded);

        var rejected = Assert.Single(
            results,
            result => !result.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus
                .ConcurrentModification,
            rejected.Status);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            verification.Request.NewEmail,
            storedUser.UserName);

        Assert.NotEqual(
            originalStamp,
            storedUser.SecurityStamp);

        Assert.True(storedUser.EmailConfirmed);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.ConsumedAt);
        Assert.Null(storedRequest.CancelledAt);

        Assert.NotEqual(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);

        Assert.Null(
            firstDb.Database.CurrentTransaction);

        Assert.Null(
            secondDb.Database.CurrentTransaction);

        var rejectedDb = results[0].Succeeded
            ? secondDb
            : firstDb;

        Assert.Empty(
            rejectedDb.ChangeTracker.Entries());
    }

    [Fact]
    public async Task CancellationAfterValidation_PreventsConfirmation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "deterministic-cancellation");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var confirmationScope =
            fixture.CreateIndependentScope();

        using var cancellationScope =
            fixture.CreateIndependentScope();

        var confirmationDb =
            confirmationScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

        var confirmationService =
            confirmationScope.ServiceProvider
                .GetRequiredService<
                    EmailChangeConfirmationService>();

        var requestStore =
            cancellationScope.ServiceProvider
                .GetRequiredService<
                    PendingEmailChangeStore>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var interceptor =
            fixture.EmailChangeConcurrency;

        var gate = interceptor.Arm(
            expectedArrivals: 1);

        var confirmationTask =
            confirmationService.ConfirmAsync(
                user.Id,
                CreateConfirmation(
                    verification.Request.Id,
                    verification.EncodedToken),
                timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(
                timeout.Token);

            Assert.Equal(1, gate.Arrivals);

            Assert.False(
                confirmationTask.IsCompleted);

            var cancelled =
                await requestStore.CancelAsync(
                    verification.Request.Id,
                    user.Id,
                    timeout.Token);

            Assert.True(cancelled);
        }
        finally
        {
            interceptor.Disarm();

            await confirmationTask;
        }

        var result = await confirmationTask;

        Assert.False(result.Succeeded);

        Assert.Equal(
            EmailChangeConfirmationStatus
                .ConcurrentModification,
            result.Status);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            originalEmail,
            storedUser.Email);

        Assert.Equal(
            originalUsername,
            storedUser.UserName);

        Assert.Equal(
            originalStamp,
            storedUser.SecurityStamp);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        Assert.NotNull(storedRequest.CancelledAt);
        Assert.Null(storedRequest.ConsumedAt);

        Assert.NotEqual(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);

        Assert.Null(
            confirmationDb.Database.CurrentTransaction);

        Assert.Empty(
            confirmationDb.ChangeTracker.Entries());
    }
}