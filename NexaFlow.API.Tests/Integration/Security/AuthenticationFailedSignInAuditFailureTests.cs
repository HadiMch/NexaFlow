using System.Net;
using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationFailedSignInAuditFailureTests
{
    [Fact]
    public async Task Login_FailedAuditPersistence_StillRejectsAuthentication()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-audit-error");
        var csrf = await fixture.GetCsrfAsync();

        fixture.SecurityEventFailure.FailNextWrite();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!,
            "IncorrectPassword!2026");

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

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