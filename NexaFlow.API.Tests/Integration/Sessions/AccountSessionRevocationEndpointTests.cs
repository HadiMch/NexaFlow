using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionRevocationEndpointTests
{
    [Fact]
    public async Task Revoke_RequiresAuthentication()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var client = fixture.CreateCookieReplayClient();

        using var response = await client.DeleteAsync(
            $"/api/account/sessions/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Revoke_RequiresCsrfToken()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-revoke-csrf");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        using var response = await fixture.Client.DeleteAsync(
            $"/api/account/sessions/{session.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Null(persisted.RevokedAt);
    }

    [Fact]
    public async Task Revoke_CannotAccessForeignSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("session-http-owner");
        var attacker = await fixture.CreateUserAsync("session-http-other");

        var csrf = await fixture.GetCsrfAsync();

        using var ownerLogin = await fixture.LoginAsync(
            csrf, owner.Email!);

        Assert.Equal(HttpStatusCode.OK, ownerLogin.StatusCode);

        var foreign = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == owner.Id);

        csrf = await fixture.GetCsrfAsync();

        using var attackerLogin = await fixture.LoginAsync(
            csrf, attacker.Email!);

        Assert.Equal(HttpStatusCode.OK, attackerLogin.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/account/sessions/{foreign.Id}");

        request.Headers.TryAddWithoutValidation(
            "X-CSRF-TOKEN", csrf);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == foreign.Id);

        Assert.Null(persisted.RevokedAt);
    }

    [Fact]
    public async Task RevokeCurrentSession_InvalidatesAuthentication()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-revoke-current");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        csrf = await fixture.GetCsrfAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/account/sessions/{session.Id}");

        request.Headers.TryAddWithoutValidation(
            "X-CSRF-TOKEN", csrf);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.NotNull(persisted.RevokedAt);
        Assert.Equal("user_requested", persisted.RevocationReason);
    }
}
