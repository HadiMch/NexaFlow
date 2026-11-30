
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationCookieSecurityTests
{
    [Fact]
    public async Task Login_IssuesSecureHostOnlyAuthenticationCookie()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("cookie-security");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var cookie = Assert.Single(
            login.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(
                "__Host-NexaFlow.Auth.",
                StringComparison.Ordinal));

        AssertCookieAttribute(cookie, "HttpOnly");
        AssertCookieAttribute(cookie, "Secure");
        AssertCookieAttribute(cookie, "SameSite=Lax");
        AssertCookieAttribute(cookie, "Path=/");

        AssertNoDomainAttribute(cookie);
    }

    [Fact]
    public async Task CsrfEndpoint_IssuesSecureHostOnlyCsrfCookie()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var response = await fixture.Client.GetAsync(
            "/api/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cookie = Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(
                "__Host-NexaFlow.Csrf=",
                StringComparison.Ordinal));

        AssertCookieAttribute(cookie, "HttpOnly");
        AssertCookieAttribute(cookie, "Secure");
        AssertCookieAttribute(cookie, "SameSite=Strict");
        AssertCookieAttribute(cookie, "Path=/");

        AssertNoDomainAttribute(cookie);
    }

    private static void AssertCookieAttribute(
        string cookie,
        string expected)
    {
        var attributes = cookie.Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        Assert.Contains(
            attributes,
            attribute => string.Equals(
                attribute,
                expected,
                StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertNoDomainAttribute(string cookie)
    {
        var attributes = cookie.Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        Assert.DoesNotContain(
            attributes,
            attribute => attribute.StartsWith(
                "Domain=",
                StringComparison.OrdinalIgnoreCase));
    }
}
