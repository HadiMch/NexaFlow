using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationReplacementTests
{
    [Fact]
    public async Task ReplacedVerification_CannotConfirmOriginalRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-replaced-request");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;

        var previous =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var replacement =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        Assert.NotEqual(
            previous.Request.Id,
            replacement.Request.Id);

        var service = CreateService(fixture);

        var rejected = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                previous.Request.Id,
                previous.EncodedToken));

        Assert.Equal(
            EmailChangeConfirmationStatus.InvalidVerification,
            rejected.Status);

        var unchangedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            originalEmail,
            unchangedUser.Email);

        Assert.Equal(
            originalStamp,
            unchangedUser.SecurityStamp);

        var previousRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == previous.Request.Id);

        Assert.NotNull(previousRequest.CancelledAt);
        Assert.Null(previousRequest.ConsumedAt);

        var accepted = await service.ConfirmAsync(
            user.Id,
            CreateConfirmation(
                replacement.Request.Id,
                replacement.EncodedToken));

        Assert.True(accepted.Succeeded);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        Assert.Equal(
            replacement.Request.NewEmail,
            storedUser.Email);

        Assert.Equal(
            replacement.Request.NewEmail,
            storedUser.UserName);
    }

    [Fact]
    public async Task ConcurrentReplacementAndConfirmation_PreserveAccountIntegrity()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-replacement-race");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalStamp = user.SecurityStamp;

        var previous =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var replacementEmail =
            $"replacement-{Guid.NewGuid():N}@example.com";

        using var confirmationScope =
            fixture.CreateIndependentScope();

        using var replacementScope =
            fixture.CreateIndependentScope();

        var confirmationService =
            confirmationScope.ServiceProvider
                .GetRequiredService<
                    EmailChangeConfirmationService>();

        var replacementStore =
            replacementScope.ServiceProvider
                .GetRequiredService<
                    PendingEmailChangeStore>();

        var token = await fixture.Users
            .GenerateChangeEmailTokenAsync(
                user,
                replacementEmail);

        var tokenService =
            new AccountVerificationTokenService();

        var now = DateTime.UtcNow;

        var replacement = new PendingEmailChange
        {
            UserId = user.Id,
            OriginalEmail = originalEmail!,
            NewEmail = replacementEmail,
            NormalizedNewEmail =
                fixture.Users.NormalizeEmail(
                    replacementEmail)!,
            TokenHash = tokenService.HashToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30)
        };

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var confirmationTask =
            confirmationService.ConfirmAsync(
                user.Id,
                CreateConfirmation(
                    previous.Request.Id,
                    previous.EncodedToken),
                timeout.Token);

        var replacementTask =
            replacementStore.ReplaceAsync(
                replacement,
                timeout.Token);

        await Task.WhenAll(
            confirmationTask,
            replacementTask);

        var confirmationResult =
            await confirmationTask;

        var replacementSucceeded =
            await replacementTask;

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        var requests =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync();

        var originalRequest = Assert.Single(
            requests,
            item => item.Id == previous.Request.Id);

        Assert.All(
            requests,
            item => Assert.False(
                item.CancelledAt != null &&
                item.ConsumedAt != null));

        Assert.True(
            requests.Count(item =>
                item.CancelledAt == null &&
                item.ConsumedAt == null) <= 1);

        if (confirmationResult.Succeeded)
        {
            Assert.NotNull(originalRequest.ConsumedAt);
            Assert.Null(originalRequest.CancelledAt);

            Assert.Equal(
                previous.Request.NewEmail,
                storedUser.Email);

            Assert.Equal(
                previous.Request.NewEmail,
                storedUser.UserName);

            Assert.NotEqual(
                originalStamp,
                storedUser.SecurityStamp);
        }
        else
        {
            Assert.True(replacementSucceeded);

            Assert.Contains(
                confirmationResult.Status,
                new[]
                {
                    EmailChangeConfirmationStatus
                        .InvalidVerification,

                    EmailChangeConfirmationStatus
                        .ConcurrentModification
                });

            Assert.NotNull(originalRequest.CancelledAt);
            Assert.Null(originalRequest.ConsumedAt);

            Assert.Equal(
                originalEmail,
                storedUser.Email);

            Assert.Equal(
                originalUsername,
                storedUser.UserName);

            Assert.Equal(
                originalStamp,
                storedUser.SecurityStamp);
        }

        if (replacementSucceeded)
        {
            var storedReplacement = Assert.Single(
                requests,
                item => item.Id == replacement.Id);

            Assert.Null(storedReplacement.ConsumedAt);
            Assert.Null(storedReplacement.CancelledAt);

            var encodedToken =
                Microsoft.AspNetCore.WebUtilities.WebEncoders
                    .Base64UrlEncode(
                        System.Text.Encoding.UTF8
                            .GetBytes(token));

            var service = CreateService(fixture);

            var replacementResult =
                await service.ConfirmAsync(
                    user.Id,
                    CreateConfirmation(
                        replacement.Id,
                        encodedToken));

            if (confirmationResult.Succeeded)
            {
                Assert.Equal(
                    EmailChangeConfirmationStatus
                        .InvalidVerification,
                    replacementResult.Status);
            }
            else
            {
                Assert.True(replacementResult.Succeeded);
            }

            var finalUser = await fixture.Db.Users
                .AsNoTracking()
                .SingleAsync(item => item.Id == user.Id);

            var expectedEmail =
                confirmationResult.Succeeded
                    ? previous.Request.NewEmail
                    : replacementEmail;

            Assert.Equal(expectedEmail, finalUser.Email);
            Assert.Equal(expectedEmail, finalUser.UserName);
        }
        else
        {
            Assert.DoesNotContain(
                requests,
                item => item.Id == replacement.Id);
        }
    }
}