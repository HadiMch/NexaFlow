using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationSignInAuditFailureTests
{
    [Fact]
    public async Task Login_AuditPersistenceFailure_DoesNotIssueAuthenticatedSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("signin-audit-rollback");
        var csrf = await fixture.GetCsrfAsync();

        fixture.SecurityEventFailure.FailNextWrite();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            login.StatusCode);

        Assert.False(
            login.Headers.TryGetValues("Set-Cookie", out var cookies) &&
            cookies.Any(cookie =>
                cookie.Contains(
                    "__Host-NexaFlow.Auth",
                    StringComparison.Ordinal)));

        using var me = await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);

        Assert.Empty(await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());
    }
}