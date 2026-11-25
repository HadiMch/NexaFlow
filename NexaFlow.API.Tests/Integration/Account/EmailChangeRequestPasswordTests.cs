using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestPasswordTests
{
    [Theory]
    [InlineData("")]
    [InlineData("incorrect-password")]
    public async Task InvalidPassword_IsRejected(string password)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-password");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(password));

        Assert.Equal(
            EmailChangeRequestStatus.PasswordVerificationFailed,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task OversizedPassword_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-password-size");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(new string('a', 257)));

        Assert.Equal(
            EmailChangeRequestStatus.PasswordVerificationFailed,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task IncorrectPassword_IncrementsFailedAttempts()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-password-attempt");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest("incorrect-password"));

        Assert.Equal(
            EmailChangeRequestStatus.PasswordVerificationFailed,
            result.Status);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(
            1,
            await fixture.Users.GetAccessFailedCountAsync(
                storedUser));

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task RepeatedIncorrectPasswords_TriggerLockout()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-password-lockout");

        var maximumAttempts = fixture.Users.Options
            .Lockout.MaxFailedAccessAttempts;

        for (var attempt = 1;
             attempt <= maximumAttempts;
             attempt++)
        {
            user = await fixture.ReloadUserAsync(user.Id);

            var result = await fixture.EmailChangeRequests
                .RequestAsync(
                    user,
                    CreateRequest("incorrect-password"));

            var expected = attempt == maximumAttempts
                ? EmailChangeRequestStatus.AccountLocked
                : EmailChangeRequestStatus.PasswordVerificationFailed;

            Assert.Equal(expected, result.Status);
        }

        var lockedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.True(
            await fixture.Users.IsLockedOutAsync(lockedUser));

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task LockedAccount_WithCorrectPassword_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-already-locked");

        var lockoutResult =
            await fixture.Users.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddMinutes(10));

        Assert.True(lockoutResult.Succeeded);

        user = await fixture.ReloadUserAsync(user.Id);

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(
                    AuthenticationTestFixture.Password));

        Assert.Equal(
            EmailChangeRequestStatus.AccountLocked,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task CorrectPassword_ResetsFailedAttempts()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-password-reset");

        var failedResult = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest("incorrect-password"));

        Assert.Equal(
            EmailChangeRequestStatus.PasswordVerificationFailed,
            failedResult.Status);

        user = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(
            1,
            await fixture.Users.GetAccessFailedCountAsync(user));

        var successfulResult = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(
                    AuthenticationTestFixture.Password));

        Assert.True(successfulResult.Succeeded);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(
            0,
            await fixture.Users.GetAccessFailedCountAsync(
                storedUser));

        Assert.Single(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task IncorrectPassword_DoesNotRevealEmailAvailability()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var requestingUser =
            await fixture.CreateUserAsync("email-privacy-requester");

        var existingUser =
            await fixture.CreateUserAsync("email-privacy-existing");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                requestingUser,
                new RequestEmailChangeDto
                {
                    NewEmail = existingUser.Email!,
                    CurrentPassword = "incorrect-password"
                });

        Assert.Equal(
            EmailChangeRequestStatus.PasswordVerificationFailed,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            requestingUser.Id);
    }

    private static RequestEmailChangeDto CreateRequest(
        string password)
    {
        return new RequestEmailChangeDto
        {
            NewEmail =
                $"replacement-{Guid.NewGuid():N}@example.com",

            CurrentPassword = password
        };
    }

    private static async Task AssertNoRequestCreatedAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        Assert.False(
            await fixture.Db.PendingEmailChanges
                .AnyAsync(request =>
                    request.UserId == userId));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}