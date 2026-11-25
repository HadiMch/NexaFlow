using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .EmailChangeConfirmationServiceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationCancellationTests
{
    [Fact]
    public async Task ConcurrentCancellationAndConfirmation_OnlyOneWins()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirm-cancel-race");

        var originalEmail = user.Email;
        var originalUsername = user.UserName;
        var originalSecurityStamp = user.SecurityStamp;

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        using var confirmationScope =
            fixture.CreateIndependentScope();

        using var cancellationScope =
            fixture.CreateIndependentScope();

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

        var confirmationTask =
            confirmationService.ConfirmAsync(
                user.Id,
                CreateConfirmation(
                    verification.Request.Id,
                    verification.EncodedToken),
                timeout.Token);

        var cancellationTask =
            requestStore.CancelAsync(
                verification.Request.Id,
                user.Id,
                timeout.Token);

        await Task.WhenAll(
            confirmationTask,
            cancellationTask);

        var confirmationResult =
            await confirmationTask;

        var cancelled =
            await cancellationTask;

        Assert.NotEqual(
            confirmationResult.Succeeded,
            cancelled);

        var storedRequest =
            await fixture.Db.PendingEmailChanges
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == verification.Request.Id);

        var storedUser = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id);

        if (confirmationResult.Succeeded)
        {
            Assert.False(cancelled);

            Assert.NotNull(storedRequest.ConsumedAt);
            Assert.Null(storedRequest.CancelledAt);

            Assert.Equal(
                verification.Request.NewEmail,
                storedUser.Email);

            Assert.Equal(
                verification.Request.NewEmail,
                storedUser.UserName);

            Assert.NotEqual(
                originalSecurityStamp,
                storedUser.SecurityStamp);
        }
        else
        {
            Assert.True(cancelled);

            Assert.Contains(
                confirmationResult.Status,
                new[]
                {
                    EmailChangeConfirmationStatus
                        .InvalidVerification,

                    EmailChangeConfirmationStatus
                        .ConcurrentModification
                });

            Assert.NotNull(storedRequest.CancelledAt);
            Assert.Null(storedRequest.ConsumedAt);

            Assert.Equal(
                originalEmail,
                storedUser.Email);

            Assert.Equal(
                originalUsername,
                storedUser.UserName);

            Assert.Equal(
                originalSecurityStamp,
                storedUser.SecurityStamp);
        }

        Assert.NotEqual(
            verification.Request.ConcurrencyStamp,
            storedRequest.ConcurrencyStamp);
    }
}