using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountIsolationTests
{
    [Fact]
    public async Task Login_TwoAccounts_PreserveIndependentAuthentication()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var first = await fixture.CreateUserAsync("multi-account-a");
        var second = await fixture.CreateUserAsync("multi-account-b");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf,
            first.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstSession = fixture.SelectedSessionId!;

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf,
            second.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondSession = fixture.SelectedSessionId!;

        Assert.NotEqual(firstSession, secondSession);

        fixture.SelectSession(firstSession);

        await AssertCurrentAccountAsync(
            fixture,
            first.Id,
            firstSession);

        fixture.SelectSession(secondSession);

        await AssertCurrentAccountAsync(
            fixture,
            second.Id,
            secondSession);

        fixture.SelectSession(firstSession);

        await AssertCurrentAccountAsync(
            fixture,
            first.Id,
            firstSession);
    }

    [Fact]
    public async Task Me_RejectsMissingSessionSelector()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync("multi-no-selector");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = fixture.SelectedSessionId!;

        fixture.ClearSessionSelection();

        using var rejected = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            rejected.StatusCode);

        fixture.SelectSession(session);

        await AssertCurrentAccountAsync(
            fixture,
            user.Id,
            session);
    }

    [Fact]
    public async Task Me_RejectsUnknownSessionWithoutFallback()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync("multi-unknown-session");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = fixture.SelectedSessionId!;

        fixture.SelectSession(Guid.NewGuid().ToString("N"));

        using var rejected = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            rejected.StatusCode);

        fixture.SelectSession(session);

        await AssertCurrentAccountAsync(
            fixture,
            user.Id,
            session);
    }

    private static async Task AssertCurrentAccountAsync(
        AuthenticationTestFixture fixture,
        string userId,
        string sessionId)
    {
        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal(sessionId, result.SessionId);
    }
}
