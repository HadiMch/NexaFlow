
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationSessionTests
{
    [Fact]
    public async Task Login_Me_Logout_UsesRealIdentityCookie()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "auth-session");

        var workspace = await fixture.CreateWorkspaceAsync(
            user);

        // Anonymous sessions cannot retrieve user information.
        using var beforeLogin = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            beforeLogin.StatusCode);

        // Authenticate with real ASP.NET Identity.
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            login.StatusCode);

        // Verify that the server issued the application cookie.
        Assert.Contains(
            login.Headers.GetValues("Set-Cookie"),
            cookie => cookie.Contains(
                "__Host-NexaFlow.Auth."));

        var loginUser = await login.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(loginUser);
        Assert.Equal(user.Id, loginUser.Id);
        Assert.Equal(user.Email, loginUser.Email);

        Assert.Contains(
            loginUser.Workspaces,
            w => w.Id == workspace.Id);

        // The session must persist across requests.
        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            me.StatusCode);

        var currentUser = await me.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(currentUser);
        Assert.Equal(user.Id, currentUser.Id);

        Assert.Contains(
            currentUser.Workspaces,
            w => w.Id == workspace.Id &&
                 w.Role == "Member");

        // A valid CSRF token is required for logout.
        var logoutCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            logoutCsrf);

        Assert.Equal(
            HttpStatusCode.NoContent,
            logout.StatusCode);

        // After logout, the cookie must no longer authenticate.
        using var afterLogout = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            afterLogout.StatusCode);
    }
}
