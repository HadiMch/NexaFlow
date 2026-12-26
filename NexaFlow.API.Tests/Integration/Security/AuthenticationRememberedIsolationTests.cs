using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedIsolationTests
{
    [Fact]
    public async Task Discovery_ReturnsMultipleRememberedAccounts()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var first = await fixture.CreateUserAsync("remembered-first");
        var second = await fixture.CreateUserAsync("remembered-second");
        var temporary = await fixture.CreateUserAsync("remembered-temporary");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf, first.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstId = fixture.SelectedSessionId;

        fixture.ClearSessionSelection();
        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf, second.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondId = fixture.SelectedSessionId;

        fixture.ClearSessionSelection();
        csrf = await fixture.GetCsrfAsync();

        using var temporaryLogin = await fixture.LoginAsync(
            csrf, temporary.Email!, rememberMe: false);

        Assert.Equal(HttpStatusCode.OK, temporaryLogin.StatusCode);

        fixture.ClearSessionSelection();
        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/remembered-sessions/list",
            csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(sessions);
        Assert.Equal(2, sessions.Count);

        Assert.Contains(sessions, item =>
            item.SessionId == firstId &&
            item.Email == first.Email);

        Assert.Contains(sessions, item =>
            item.SessionId == secondId &&
            item.Email == second.Email);

        Assert.DoesNotContain(sessions, item =>
            item.Email == temporary.Email);

        Assert.Null(fixture.SelectedSessionId);

        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}
