using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionListingEndpointTests
{
    [Fact]
    public async Task AnonymousRequest_ReturnsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var client = fixture.CreateCookieReplayClient();

        using var response = await client.GetAsync(
            "/api/account/sessions");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsCurrentSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-list");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(
            "/api/account/sessions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<AccountSessionResponseDto>>();

        Assert.NotNull(sessions);

        var session = Assert.Single(sessions);

        Assert.True(session.IsCurrent);
        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.True(session.ExpiresAt > session.CreatedAt);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task List_ExcludesOtherAccounts()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var first = await fixture.CreateUserAsync("session-list-first");
        var second = await fixture.CreateUserAsync("session-list-second");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf, first.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf, second.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var sessions = await fixture.Client
            .GetFromJsonAsync<List<AccountSessionResponseDto>>(
                "/api/account/sessions");

        Assert.NotNull(sessions);
        Assert.True(Assert.Single(sessions).IsCurrent);
    }

    [Fact]
    public async Task List_MarksExactlyOneCurrentSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-list-multiple");

        for (var i = 0; i < 3; i++)
        {
            var csrf = await fixture.GetCsrfAsync();

            using var login = await fixture.LoginAsync(
                csrf, user.Email!);

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }

        var sessions = await fixture.Client
            .GetFromJsonAsync<List<AccountSessionResponseDto>>(
                "/api/account/sessions");

        Assert.NotNull(sessions);
        Assert.Equal(3, sessions.Count);

        Assert.Single(sessions, session => session.IsCurrent);
        Assert.True(sessions[0].IsCurrent);
    }
}
