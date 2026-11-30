using System.Net;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountTicketTests
{
    private static string CaptureCookie(
        HttpResponseMessage response,
        string sessionId)
    {
        var name = AccountSessionSelector.GetCookieName(
            Guid.ParseExact(sessionId, "N"));

        return response.Headers
            .GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(
                name + "=",
                StringComparison.Ordinal))
            .Split(';', 2)[0];
    }

    private static async Task<HttpStatusCode> ReplayAsync(
        HttpClient client,
        string sessionId,
        string cookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        request.Headers.Add(
            AccountSessionSelector.HeaderName,
            sessionId);

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookie);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Me_RejectsTicketSubstitution(
        bool sameAccount)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var first = await fixture.CreateUserAsync("ticket-a");

        var second = sameAccount
            ? first
            : await fixture.CreateUserAsync("ticket-b");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf,
            first.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstSession = fixture.SelectedSessionId!;
        var firstCookie = CaptureCookie(firstLogin, firstSession);

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf,
            second.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondSession = fixture.SelectedSessionId!;
        var secondCookie = CaptureCookie(secondLogin, secondSession);

        Assert.NotEqual(firstSession, secondSession);

        using var replay = fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replay, firstSession, firstCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replay, secondSession, secondCookie));

        var substitutedCookie =
            AccountSessionSelector.CookiePrefix +
            secondSession + "=" +
            firstCookie.Split('=', 2)[1];

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(
                replay,
                secondSession,
                substitutedCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replay, firstSession, firstCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replay, secondSession, secondCookie));
    }

    [Fact]
    public async Task Logout_RejectsRevokedTicketReplay()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync("multi-replay");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = fixture.SelectedSessionId!;
        var cookie = CaptureCookie(login, session);

        using var replay = fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replay, session, cookie));

        csrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            csrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replay, session, cookie));

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var freshLogin = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, freshLogin.StatusCode);

        Assert.NotEqual(session, fixture.SelectedSessionId);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replay, session, cookie));
    }
}
