using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionBulkRevocationEndpointTests
{
    [Fact]
    public async Task RevokeOthers_PreservesCurrentSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-bulk-http");

        var cookies = new List<string>();

        for (var i = 0; i < 3; i++)
        {
            var csrf = await fixture.GetCsrfAsync();

            using var login = await fixture.LoginAsync(
                csrf, user.Email!);

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);

            cookies.Add(login.Headers.GetValues("Set-Cookie")
                .Single(cookie => cookie.StartsWith(
                    "__Host-NexaFlow.Auth.",
                    StringComparison.Ordinal))
                .Split(';', 2)[0]);
        }

        var token = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/account/sessions/revoke-others",
            token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var sessions = await fixture.Client
            .GetFromJsonAsync<List<AccountSessionResponseDto>>(
                "/api/account/sessions");

        Assert.NotNull(sessions);
        Assert.True(Assert.Single(sessions).IsCurrent);

        using var replayClient = fixture.CreateCookieReplayClient();

        for (var i = 0; i < cookies.Count; i++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "/api/auth/me");

            Assert.True(AuthenticationCookieReplayHelper.Attach(request.Headers, cookies[i]));

            using var replay = await replayClient.SendAsync(request);

            Assert.Equal(
                i == cookies.Count - 1
                    ? HttpStatusCode.OK
                    : HttpStatusCode.Unauthorized,
                replay.StatusCode);
        }
    }

    [Fact]
    public async Task RevokeOthers_RejectsMissingCsrfToken()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-bulk-csrf");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.PostAsync(
            "/api/account/sessions/revoke-others",
            null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
