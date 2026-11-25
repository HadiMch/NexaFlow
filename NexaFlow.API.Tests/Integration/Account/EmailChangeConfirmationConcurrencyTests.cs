using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentConfirmation_OnlyOneAttemptSucceeds()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-concurrent");

        var originalSecurityStamp =
            user.SecurityStamp;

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

        var results = await Task.WhenAll(
            firstService.ConfirmAsync(
                user.Id,
                CreateConfirmation(
                    verification.Request.Id,
                    verification.EncodedToken),
                timeout.Token),

            secondService.ConfirmAsync(
                user.Id,
                CreateConfirmation(
                    verification.Request.Id,
                    verification.EncodedToken),
                timeout.Token));

        Assert.Single(
            results,
            result => result.Succeeded);

        var rejected = Assert.Single(
            results,
            result => !result.Succeeded);

        Assert.Contains(
            rejected.Status,
            new[]
            {
                EmailChangeConfirmationStatus
                    .InvalidVerification,

                EmailChangeConfirmationStatus
                    .ConcurrentModification
            });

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
            originalSecurityStamp,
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
    }

    [Fact]
    public async Task CompetingAccountsForSameEmail_OnlyOneSucceeds()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var firstUser = await fixture.CreateUserAsync(
            "confirm-competing-first");

        var secondUser = await fixture.CreateUserAsync(
            "confirm-competing-second");

        var firstOriginalEmail = firstUser.Email;
        var secondOriginalEmail = secondUser.Email;

        var firstOriginalStamp =
            firstUser.SecurityStamp;

        var secondOriginalStamp =
            secondUser.SecurityStamp;

        var firstVerification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, firstUser);

        var targetEmail =
            firstVerification.Request.NewEmail;

        var requestResult =
            await fixture.EmailChangeRequests.RequestAsync(
                secondUser,
                new NexaFlow.API.DTOs.Account
                    .RequestEmailChangeDto
                {
                    NewEmail = targetEmail,
                    CurrentPassword =
                        AuthenticationTestFixture.Password
                });

        Assert.True(requestResult.Succeeded);

        var secondPending =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == secondUser.Id);

        var message =
            fixture.EmailSender.Messages.Last();

        var link = message.TextBody
            .Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://",
                StringComparison.Ordinal));

        var parameters =
            Microsoft.AspNetCore.WebUtilities.QueryHelpers
                .ParseQuery(
                    new Uri(link).Fragment.TrimStart('#'));

        var secondToken =
            parameters["token"].ToString();

        Assert.Equal(
            secondPending.Id,
            Guid.Parse(
                parameters["requestId"].ToString()));

        using var firstScope =
            fixture.CreateIndependentScope();

        using var secondScope =
            fixture.CreateIndependentScope();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<
                EmailChangeConfirmationService>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            firstService.ConfirmAsync(
                firstUser.Id,
                CreateConfirmation(
                    firstVerification.Request.Id,
                    firstVerification.EncodedToken),
                timeout.Token),

            secondService.ConfirmAsync(
                secondUser.Id,
                CreateConfirmation(
                    secondPending.Id,
                    secondToken),
                timeout.Token));

        Assert.Single(
            results,
            result => result.Succeeded);

        var rejected = Assert.Single(
            results,
            result => !result.Succeeded);

        Assert.Contains(
            rejected.Status,
            new[]
            {
                EmailChangeConfirmationStatus
                    .EmailUnavailable,

                EmailChangeConfirmationStatus
                    .ConcurrentModification
            });

        var firstStored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == firstUser.Id);

        var secondStored = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == secondUser.Id);

        var firstWon = results[0].Succeeded;

        var winner = firstWon
            ? firstStored
            : secondStored;

        var loser = firstWon
            ? secondStored
            : firstStored;

        Assert.Equal(targetEmail, winner.Email);
        Assert.Equal(targetEmail, winner.UserName);

        Assert.Equal(
            firstWon
                ? secondOriginalEmail
                : firstOriginalEmail,
            loser.Email);

        Assert.Equal(
            firstWon
                ? secondOriginalEmail
                : firstOriginalEmail,
            loser.UserName);

        Assert.Equal(
            firstWon
                ? secondOriginalStamp
                : firstOriginalStamp,
            loser.SecurityStamp);

        var requestIds = new[]
        {
            firstVerification.Request.Id,
            secondPending.Id
        };

        var requests =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .Where(item =>
                    requestIds.Contains(item.Id))
                .ToListAsync();

        Assert.Equal(2, requests.Count);

        var consumed = Assert.Single(
            requests,
            item => item.ConsumedAt != null);

        Assert.Equal(
            winner.Id,
            consumed.UserId);

        var unconsumed = Assert.Single(
            requests,
            item => item.ConsumedAt == null);

        Assert.Equal(
            loser.Id,
            unconsumed.UserId);

        Assert.Null(unconsumed.CancelledAt);
    }
}