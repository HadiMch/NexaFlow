using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountCsrfTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Logout_RejectsCsrfTokenFromDifferentSession(
        bool sameAccount)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var first = await fixture.CreateUserAsync("multi-csrf-a");

        var second = sameAccount
            ? first
            : await fixture.CreateUserAsync("multi-csrf-b");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf,
            first.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstSession = fixture.SelectedSessionId!;
        var firstCsrf = await fixture.GetCsrfAsync();

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf,
            second.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondSession = fixture.SelectedSessionId!;
        var secondCsrf = await fixture.GetCsrfAsync();

        Assert.NotEqual(firstSession, secondSession);

        using var rejected = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            firstCsrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            rejected.StatusCode);

        using var secondMe = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, secondMe.StatusCode);

        fixture.SelectSession(firstSession);

        using var reverseRejected = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            secondCsrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            reverseRejected.StatusCode);

        using var firstMe = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, firstMe.StatusCode);

        using var validLogout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            firstCsrf);

        Assert.Equal(
            HttpStatusCode.NoContent,
            validLogout.StatusCode);

        fixture.SelectSession(secondSession);

        using var remaining = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, remaining.StatusCode);
    }

    [Fact]
    public async Task Logout_RejectsAnonymousCsrfToken()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync(
            "multi-csrf-anonymous");

        var anonymousCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            anonymousCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var rejected = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            anonymousCsrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            rejected.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
