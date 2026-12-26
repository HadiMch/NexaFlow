using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedSessionTests
{
    private const string Endpoint =
        "/api/auth/remembered-sessions/list";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Discovery_ReturnsOnlyPersistentSessions(
        bool rememberMe)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("remembered-list");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: rememberMe);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var sessionId = fixture.SelectedSessionId;

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint, csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(sessions);

        if (rememberMe)
        {
            var session = Assert.Single(sessions);

            Assert.Equal(sessionId, session.SessionId);
            Assert.Equal(user.Email, session.Email);
        }
        else
        {
            Assert.Empty(sessions);
        }

        Assert.Null(fixture.SelectedSessionId);
    }

    [Fact]
    public async Task Discovery_WithoutCookiesReturnsEmptyList()
    {
        await using var fixture = new AuthenticationTestFixture();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint, csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(sessions);
        Assert.Empty(sessions);
    }

    [Fact]
    public async Task Discovery_RejectsMissingCsrfToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var response = await fixture.Client.PostAsync(
            Endpoint, null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
