using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountCapacityPersistenceTests
{
    [Fact]
    public async Task Login_CapacityRejection_DoesNotLeaveActiveSession()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var user = await fixture.CreateUserAsync(
            "multi-capacity-persistence");

        for (var index = 0;
             index < AccountSessionCookieBudget.MaximumSessions;
             index++)
        {
            fixture.ClearSessionSelection();

            var csrf = await fixture.GetCsrfAsync();

            using var login = await fixture.LoginAsync(
                csrf,
                user.Email!);

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }

        fixture.ClearSessionSelection();

        var rejectedCsrf = await fixture.GetCsrfAsync();

        using var rejected = await fixture.LoginAsync(
            rejectedCsrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Conflict,
            rejected.StatusCode);

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(
            AccountSessionCookieBudget.MaximumSessions,
            sessions.Count(item => item.RevokedAt is null));

        Assert.Equal(
            AccountSessionCookieBudget.MaximumSessions + 1,
            sessions.Count);

        Assert.Single(
            sessions, item => item.RevokedAt is not null);
    }
}
