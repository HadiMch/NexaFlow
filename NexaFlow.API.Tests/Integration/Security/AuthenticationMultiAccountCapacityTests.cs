using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountCapacityTests
{
    [Fact]
    public async Task Login_RejectsExhaustedCapacityAndPreservesSessions()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync("multi-capacity");

        var sessions = new List<string>();

        for (var index = 0;
             index < AccountSessionCookieBudget.MaximumSessions;
             index++)
        {
            fixture.ClearSessionSelection();

            var csrf = await fixture.GetCsrfAsync();

            using var login = await fixture.LoginAsync(
                csrf,
                user.Email!);

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);

            sessions.Add(fixture.SelectedSessionId!);
        }

        Assert.Equal(
            sessions.Count,
            sessions.Distinct().Count());

        fixture.ClearSessionSelection();

        var rejectedCsrf = await fixture.GetCsrfAsync();

        using var rejected = await fixture.LoginAsync(
            rejectedCsrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Conflict,
            rejected.StatusCode);

        var body = await rejected.Content.ReadAsStringAsync();

        Assert.Contains("session_capacity_reached", body);

        Assert.Null(fixture.SelectedSessionId);

        if (rejected.Headers.TryGetValues(
                "Set-Cookie",
                out var cookies))
        {
            Assert.DoesNotContain(
                cookies,
                cookie => cookie.StartsWith(
                    AccountSessionSelector.CookiePrefix,
                    StringComparison.Ordinal));
        }

        foreach (var session in sessions)
        {
            fixture.SelectSession(session);

            using var me = await fixture.Client.GetAsync(
                "/api/auth/me");

            Assert.Equal(HttpStatusCode.OK, me.StatusCode);

            var account = await me.Content
                .ReadFromJsonAsync<AuthenticatedUserDto>();

            Assert.NotNull(account);
            Assert.Equal(user.Id, account.Id);
            Assert.Equal(session, account.SessionId);
        }

        fixture.SelectSession(sessions[0]);

        var logoutCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            logoutCsrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        fixture.ClearSessionSelection();

        var freshCsrf = await fixture.GetCsrfAsync();

        using var freshLogin = await fixture.LoginAsync(
            freshCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, freshLogin.StatusCode);

        Assert.DoesNotContain(
            fixture.SelectedSessionId!,
            sessions);
    }
}
