using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    [InlineData("first@example.com,second@example.com")]
    [InlineData("recipient@example.com\r\nBcc:other@example.com")]
    public async Task InvalidEmail_IsRejected(string email)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-invalid");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(email));

        Assert.Equal(
            EmailChangeRequestStatus.InvalidEmail,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task InactiveAccount_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-inactive",
            isActive: false);

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(CreateEmail()));

        Assert.Equal(
            EmailChangeRequestStatus.InactiveAccount,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task CurrentEmail_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-unchanged");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(user.Email!));

        Assert.Equal(
            EmailChangeRequestStatus.EmailUnchanged,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task CurrentEmailWithDifferentCase_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-case");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                CreateRequest(
                    user.Email!.ToUpperInvariant()));

        Assert.Equal(
            EmailChangeRequestStatus.EmailUnchanged,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            user.Id);
    }

    [Fact]
    public async Task ExistingAccountEmail_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var requestingUser =
            await fixture.CreateUserAsync("email-requester");

        var existingUser =
            await fixture.CreateUserAsync("email-existing");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                requestingUser,
                CreateRequest(existingUser.Email!));

        Assert.Equal(
            EmailChangeRequestStatus.EmailUnavailable,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            requestingUser.Id);
    }

    [Fact]
    public async Task ExistingEmailWithDifferentCase_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var requestingUser =
            await fixture.CreateUserAsync("email-requester-case");

        var existingUser =
            await fixture.CreateUserAsync("email-existing-case");

        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                requestingUser,
                CreateRequest(
                    existingUser.Email!.ToUpperInvariant()));

        Assert.Equal(
            EmailChangeRequestStatus.EmailUnavailable,
            result.Status);

        await AssertNoRequestCreatedAsync(
            fixture,
            requestingUser.Id);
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

    private static RequestEmailChangeDto CreateRequest(
        string email)
    {
        return new RequestEmailChangeDto
        {
            NewEmail = email,
            CurrentPassword =
                AuthenticationTestFixture.Password
        };
    }

    private static string CreateEmail()
    {
        return $"replacement-{Guid.NewGuid():N}@example.com";
    }
}