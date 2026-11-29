using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountFailedSignInEndpointTests
{
    [Fact]
    public async Task Login_InvalidCredentials_RecordFailedActivity()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-login-event");

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/login",
            csrf,
            new
            {
                email = user.Email,
                password = "Incorrect-Password-2026!"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        var item = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(record => record.UserId == user.Id);

        Assert.Equal(
            AccountSecurityEventType.SignInFailed,
            item.Type);

        Assert.Null(item.SessionId);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(session => session.UserId == user.Id));
    }

    [Fact]
    public async Task Login_RepeatedFailures_RespectEventThrottle()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-login-throttle");

        for (var index = 0; index < 3; index++)
        {
            var csrf = await fixture.GetCsrfAsync();

            using var response = await fixture.PostWithCsrfAsync(
                "/api/auth/login",
                csrf,
                new
                {
                    email = user.Email,
                    password = "Incorrect-Password-2026!"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.SignInFailed));
    }

    [Fact]
    public async Task Login_UnknownAndKnownAccounts_ReturnSameRejection()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("login-enumeration");

        var csrf = await fixture.GetCsrfAsync();

        using var known = await fixture.PostWithCsrfAsync(
            "/api/auth/login",
            csrf,
            new
            {
                email = user.Email,
                password = "Incorrect-Password-2026!"
            });

        csrf = await fixture.GetCsrfAsync();

        using var unknown = await fixture.PostWithCsrfAsync(
            "/api/auth/login",
            csrf,
            new
            {
                email = $"{Guid.NewGuid():N}@example.com",
                password = "Incorrect-Password-2026!"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, known.StatusCode);
        Assert.Equal(known.StatusCode, unknown.StatusCode);

        Assert.Equal(
            await known.Content.ReadAsStringAsync(),
            await unknown.Content.ReadAsStringAsync());
    }
}
