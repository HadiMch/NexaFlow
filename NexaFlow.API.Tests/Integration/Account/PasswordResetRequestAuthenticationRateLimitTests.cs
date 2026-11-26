using System.Net;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetRequestAuthenticationRateLimitTests
{
    private const string Endpoint =
        "/api/account/password-reset/request";

    [Fact]
    public async Task SigningIn_DoesNotResetRecoveryRateLimit()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var user = await fixture.CreateUserAsync(
            "reset-auth-rate-limit");

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 5; index++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new { Email = $"synthetic-{index}@example.com" });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var authenticatedCsrf = await fixture.GetCsrfAsync();

        using var rejected = await fixture.PostWithCsrfAsync(
            Endpoint,
            authenticatedCsrf,
            new { user.Email });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);
    }

    [Fact]
    public async Task AnonymousAndAuthenticatedRequests_ShareBudget()
    {
        await using var fixture = new AuthenticationTestFixture(
            enablePasswordResetSubmission: true);

        var user = await fixture.CreateUserAsync(
            "reset-shared-budget");

        var csrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 2; index++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                csrf,
                new { Email = $"anonymous-{index}@example.com" });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var authenticatedCsrf = await fixture.GetCsrfAsync();

        for (var index = 0; index < 3; index++)
        {
            using var response = await fixture.PostWithCsrfAsync(
                Endpoint,
                authenticatedCsrf,
                new { Email = $"authenticated-{index}@example.com" });

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        using var rejected = await fixture.PostWithCsrfAsync(
            Endpoint,
            authenticatedCsrf,
            new { user.Email });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);
    }
}
