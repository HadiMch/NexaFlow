using System.Net;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AccountSessionAuthenticatedCleanupTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Me_RemovesStaleCookiesAndPreservesAuthenticatedSession(
        int staleCount)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "authenticated-cleanup");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var sessionId = Guid.ParseExact(
            fixture.SelectedSessionId!, "N");

        var activeName =
            AccountSessionSelector.GetCookieName(sessionId);

        var activeCookie = login.Headers
            .GetValues("Set-Cookie")
            .Single(value => value.StartsWith(
                activeName + "=",
                StringComparison.Ordinal))
            .Split(';', 2)[0];

        var staleNames = Enumerable.Range(0, staleCount)
            .Select(_ => AccountSessionSelector.GetCookieName(
                Guid.NewGuid()))
            .ToArray();

        using var client = fixture.CreateCookieReplayClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/api/auth/me");

        request.Headers.Add(
            AccountSessionSelector.HeaderName,
            fixture.SelectedSessionId!);

        var cookies = new[] { activeCookie }
            .Concat(staleNames.Select(name => name + "=stale"));

        Assert.True(request.Headers.TryAddWithoutValidation(
            "Cookie", string.Join("; ", cookies)));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var headers = response.Headers
            .GetValues("Set-Cookie")
            .ToArray();

        foreach (var name in staleNames)
        {
            Assert.Contains(headers, value =>
                value.StartsWith(name + "=",
                    StringComparison.Ordinal) &&
                (value.Contains("expires=",
                    StringComparison.OrdinalIgnoreCase) ||
                 value.Contains("max-age=0",
                    StringComparison.OrdinalIgnoreCase)));
        }

        Assert.DoesNotContain(headers, value =>
            value.StartsWith(activeName + "=",
                StringComparison.Ordinal));

        using var followUp = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, followUp.StatusCode);
    }
}
