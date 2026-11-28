using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionTwoFactorSecurityTests
{
    [Fact]
    public async Task Login_CannotBypassEnabledTwoFactorAuthentication()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-two-factor");

        var result = await fixture.Users.SetTwoFactorEnabledAsync(
            user,
            true);

        Assert.True(result.Succeeded);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            login.StatusCode);

        if (login.Headers.TryGetValues(
            "Set-Cookie",
            out var cookies))
        {
            Assert.DoesNotContain(
                cookies,
                cookie => cookie.StartsWith(
                    "__Host-NexaFlow.Auth=",
                    StringComparison.Ordinal));
        }

        Assert.False(await fixture.Db.AccountSessions
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            me.StatusCode);
    }
}
