using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeRequestValidationHttpTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@example.com\r\nBcc: other@example.com")]
    public async Task InvalidEmail_IsRejected(string? email)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-validation");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            new
            {
                NewEmail = email,
                CurrentPassword =
                    AuthenticationTestFixture.Password
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingPassword_IsRejected(string? password)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-missing-password");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            new
            {
                NewEmail = CreateEmail(),
                CurrentPassword = password
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OversizedInput_IsRejected(bool oversizedEmail)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-oversized");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            new
            {
                NewEmail = oversizedEmail
                    ? new string('a', 255) + "@example.com"
                    : CreateEmail(),

                CurrentPassword = oversizedEmail
                    ? AuthenticationTestFixture.Password
                    : new string('a', 257)
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    private static async Task AssertUnchangedAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == userId));

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == userId));

        var stored = await fixture.ReloadUserAsync(userId);

        Assert.Equal(0, stored.AccessFailedCount);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
