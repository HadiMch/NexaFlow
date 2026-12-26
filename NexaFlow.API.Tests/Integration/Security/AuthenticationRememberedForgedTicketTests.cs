using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedForgedTicketTests
{
    [Fact]
    public async Task Discovery_RejectsTicketWithSubstitutedSessionIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var first = await fixture.CreateUserAsync("remembered-forged-first");
        var second = await fixture.CreateUserAsync("remembered-forged-second");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf, first.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstId = fixture.SelectedSessionId!;

        var firstCookie = firstLogin.Headers
            .GetValues("Set-Cookie")
            .Single(value => value.StartsWith(
                AccountSessionSelector.CookiePrefix + firstId + "=",
                StringComparison.Ordinal))
            .Split(';', 2)[0];

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf, second.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondId = fixture.SelectedSessionId!;

        Assert.NotEqual(firstId, secondId);

        using var client = fixture.CreateCookieReplayClient();

        using var csrfResponse = await client.GetAsync(
            "/api/auth/csrf");

        Assert.Equal(HttpStatusCode.OK, csrfResponse.StatusCode);

        using var csrfBody = System.Text.Json.JsonDocument.Parse(
            await csrfResponse.Content.ReadAsStringAsync());

        var token = csrfBody.RootElement
            .GetProperty("token").GetString()!;

        var csrfCookie = csrfResponse.Headers
            .GetValues("Set-Cookie")
            .Single(value => value.StartsWith(
                "__Host-NexaFlow.Csrf=",
                StringComparison.Ordinal))
            .Split(';', 2)[0];

        var forgedCookie =
            AccountSessionSelector.CookiePrefix +
            secondId + "=" +
            firstCookie.Split('=', 2)[1];

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/remembered-sessions/list");

        request.Headers.Add("X-CSRF-TOKEN", token);

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            csrfCookie + "; " + forgedCookie);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(sessions);
        Assert.Empty(sessions);
    }
}
