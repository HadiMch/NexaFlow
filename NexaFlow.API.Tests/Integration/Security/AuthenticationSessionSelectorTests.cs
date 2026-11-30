using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationSessionSelectorTests
{
    [Fact]
    public async Task Login_ReturnsValidServerGeneratedSessionIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "session-selector-login");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var result = await login.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(result);

        Assert.True(AccountSessionSelector.TryParse(
            result.SessionId,
            out var sessionId));

        Assert.Equal(result.SessionId, fixture.SelectedSessionId);

        var session = await fixture.Db.AccountSessions
            .FindAsync(sessionId);

        Assert.NotNull(session);
        Assert.Equal(user.Id, session.UserId);
    }

    [Fact]
    public async Task Me_ReturnsCurrentAuthenticatedSessionIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "session-selector-me");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var result = await me.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(fixture.SelectedSessionId, result.SessionId);
    }

    [Fact]
    public async Task Reauthentication_ReturnsNewSessionIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "session-selector-reauth");

        var csrf = await fixture.GetCsrfAsync();

        using var first = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var firstSession = fixture.SelectedSessionId;

        csrf = await fixture.GetCsrfAsync();

        using var second = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        Assert.NotNull(fixture.SelectedSessionId);
        Assert.NotEqual(firstSession, fixture.SelectedSessionId);
    }
}
