using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AccountSessionStaleCookieMiddlewareTests
{
    [Fact]
    public async Task Middleware_DeletesCookieForRevokedSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("middleware-revoked");
        var now = DateTime.UtcNow;

        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-2),
            now.AddHours(2), now.AddHours(-1), now);

        var response = await SendRequestAsync(
            fixture, Cookie(session.Id, "ticket"));

        AssertCookieDeleted(response, session.Id);
    }

    [Fact]
    public async Task Middleware_DeletesCookieForExpiredSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("middleware-expired");
        var now = DateTime.UtcNow;

        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-3),
            now.AddMinutes(-1), now.AddHours(-2));

        var response = await SendRequestAsync(
            fixture, Cookie(session.Id, "ticket"));

        AssertCookieDeleted(response, session.Id);
    }

    [Fact]
    public async Task Middleware_DeletesCookieForMissingSession()
    {
        await using var fixture = new AuthenticationTestFixture();

        var missingId = Guid.NewGuid();

        var response = await SendRequestAsync(
            fixture, Cookie(missingId, "ticket"));

        AssertCookieDeleted(response, missingId);
    }

    [Fact]
    public async Task Middleware_PreservesActiveSessionCookie()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("middleware-active");
        var now = DateTime.UtcNow;

        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-1),
            now.AddHours(1), now.AddMinutes(-5));

        var response = await SendRequestAsync(
            fixture, Cookie(session.Id, "ticket"));

        AssertCookieNotDeleted(response, session.Id);
    }

    [Fact]
    public async Task Middleware_DeletesPrimaryAndChunkedCookies()
    {
        await using var fixture = new AuthenticationTestFixture();

        var sessionId = Guid.NewGuid();
        var cookieName =
            AccountSessionSelector.GetCookieName(sessionId);

        var requestCookie =
            $"{cookieName}=chunks-2; " +
            $"{cookieName}C1=firstchunk; " +
            $"{cookieName}C2=secondchunk";

        var response = await SendRequestAsync(
            fixture, requestCookie);

        AssertCookieHeaderDeleted(response, cookieName);
        AssertCookieHeaderDeleted(response, cookieName + "C1");
        AssertCookieHeaderDeleted(response, cookieName + "C2");
    }

    [Fact]
    public async Task Middleware_DeletesOnlyStaleAccountCookie()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("middleware-isolation");
        var now = DateTime.UtcNow;

        var activeSession = await AddSessionAsync(
            fixture, user, now.AddHours(-1),
            now.AddHours(1), now.AddMinutes(-5));

        var missingSessionId = Guid.NewGuid();

        var requestCookie =
            Cookie(missingSessionId, "stale-ticket") + "; " +
            Cookie(activeSession.Id, "active-ticket");

        var response = await SendRequestAsync(
            fixture, requestCookie);

        AssertCookieDeleted(response, missingSessionId);
        AssertCookieNotDeleted(response, activeSession.Id);
    }

    [Fact]
    public async Task Middleware_IgnoresMalformedSessionCookieNames()
    {
        await using var fixture = new AuthenticationTestFixture();

        var prefix = AccountSessionSelector.CookiePrefix;

        var response = await SendRequestAsync(
            fixture,
            $"{prefix}invalid=ticket; " +
            $"{prefix}123=malformed; " +
            $"{prefix}00000000000000000000000000000000C9=chunk");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.DoesNotContain(
            GetSetCookieHeaders(response),
            header => header.StartsWith(
                prefix,
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task Middleware_AllowsAnonymousRequestsWithoutAuthenticationCookies()
    {
        await using var fixture = new AuthenticationTestFixture();

        var response = await SendRequestAsync(
            fixture,
            string.Empty);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.DoesNotContain(
            GetSetCookieHeaders(response),
            header => header.StartsWith(
                AccountSessionSelector.CookiePrefix,
                StringComparison.Ordinal));
    }
    private static async Task<HttpResponseMessage> SendRequestAsync(
        AuthenticationTestFixture fixture,
        string cookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/api/auth/csrf");

        request.Headers.TryAddWithoutValidation(
            "Cookie", cookie);

        return await fixture.Client.SendAsync(request);
    }

    private static string Cookie(Guid sessionId, string value)
    {
        return AccountSessionSelector.GetCookieName(sessionId)
            + "=" + value;
    }

    private static void AssertCookieDeleted(
        HttpResponseMessage response,
        Guid sessionId)
    {
        AssertCookieHeaderDeleted(
            response,
            AccountSessionSelector.GetCookieName(sessionId));
    }

    private static void AssertCookieNotDeleted(
        HttpResponseMessage response,
        Guid sessionId)
    {
        var name = AccountSessionSelector.GetCookieName(sessionId);

        Assert.DoesNotContain(
            GetSetCookieHeaders(response),
            header => header.StartsWith(
                name + "=", StringComparison.OrdinalIgnoreCase) &&
                header.Contains(
                    "expires=", StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertCookieHeaderDeleted(
        HttpResponseMessage response,
        string name)
    {
        Assert.Contains(
            GetSetCookieHeaders(response),
            header => header.StartsWith(
                name + "=", StringComparison.OrdinalIgnoreCase) &&
                (header.Contains(
                    "expires=", StringComparison.OrdinalIgnoreCase) ||
                 header.Contains(
                    "max-age=0", StringComparison.OrdinalIgnoreCase)));
    }

    private static IEnumerable<string> GetSetCookieHeaders(
        HttpResponseMessage response)
    {
        return response.Headers.TryGetValues(
            "Set-Cookie", out var headers)
            ? headers
            : [];
    }

    private static async Task<AccountSession> AddSessionAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user,
        DateTime createdAt,
        DateTime expiresAt,
        DateTime lastSeenAt,
        DateTime? revokedAt = null)
    {
        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
            LastSeenAt = lastSeenAt,
            RevokedAt = revokedAt,
            RevocationReason = revokedAt is null ? null : "user_logout"
        };

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        return session;
    }
}
