using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationPersistentLifecycleTests
{
    [Fact]
    public async Task PersistentLogin_AllowsAuthenticatedRequests()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-http");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PersistentLogout_RevokesServerSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-logout");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var authenticatedCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            authenticatedCsrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.True(session.IsPersistent);
        Assert.NotNull(session.RevokedAt);

        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PersistentLogin_RejectsExpiredServerSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-http-expiry");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .SingleAsync(item => item.UserId == user.Id);

        session.CreatedAt = DateTime.UtcNow.AddDays(-31);
        session.LastSeenAt = session.CreatedAt;
        session.ExpiresAt = session.CreatedAt.AddDays(30);

        await fixture.Db.SaveChangesAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
