using System.Net;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeHttpSessionTests
{
    [Fact]
    public async Task SuccessfulConfirmation_RevokesAllIssuedCookies()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-multi-session");

        var firstCookie = await IssueCookieAsync(
            fixture, user.Email!);

        var secondCookie = await IssueCookieAsync(
            fixture, user.Email!);

        using var firstClient =
            fixture.CreateCookieReplayClient();

        using var secondClient =
            fixture.CreateCookieReplayClient();

        await AssertSessionAsync(
            firstClient, firstCookie, HttpStatusCode.OK);

        await AssertSessionAsync(
            secondClient, secondCookie, HttpStatusCode.OK);

        var csrf = await fixture.GetCsrfAsync();
        var newEmail = CreateEmail();

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(newEmail));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        // Requesting a change must not revoke existing sessions.
        await AssertSessionAsync(
            firstClient, firstCookie, HttpStatusCode.OK);

        await AssertSessionAsync(
            secondClient, secondCookie, HttpStatusCode.OK);

        using var confirmed = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = verification.RequestId.ToString(),
                verification.Token
            });

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        await AssertSessionAsync(
            firstClient, firstCookie, HttpStatusCode.Unauthorized);

        await AssertSessionAsync(
            secondClient, secondCookie, HttpStatusCode.Unauthorized);

        using var current =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            current.StatusCode);

        var newCookie = await IssueCookieAsync(
            fixture, newEmail);

        using var newClient =
            fixture.CreateCookieReplayClient();

        await AssertSessionAsync(
            newClient, newCookie, HttpStatusCode.OK);

        // Reauthentication must not reactivate revoked cookies.
        await AssertSessionAsync(
            firstClient, firstCookie, HttpStatusCode.Unauthorized);

        await AssertSessionAsync(
            secondClient, secondCookie, HttpStatusCode.Unauthorized);
    }

    private static async Task<string> IssueCookieAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cookies = response.Headers.GetValues("Set-Cookie");

        var cookie = Assert.Single(cookies.Where(value =>
            value.StartsWith(
                "__Host-NexaFlow.Auth=",
                StringComparison.Ordinal)));

        return cookie.Split(';', 2)[0];
    }

    private static async Task AssertSessionAsync(
        HttpClient client,
        string cookie,
        HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/api/auth/me");

        request.Headers.TryAddWithoutValidation(
            "Cookie", cookie);

        using var response =
            await client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }
}
