using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationRememberedRejectionTests
{
    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("nonpersistent")]
    [InlineData("expiration-mismatch")]
    public async Task Discovery_RejectsInvalidServerSession(
        string invalidation)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("remembered-rejected");
        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .SingleAsync(item => item.UserId == user.Id);

        switch (invalidation)
        {
            case "revoked":
                session.RevokedAt = DateTime.UtcNow;
                session.RevocationReason = "Logout";
                break;

            case "expired":
                session.CreatedAt = DateTime.UtcNow.AddDays(-31);
                session.LastSeenAt = session.CreatedAt;
                session.ExpiresAt = session.CreatedAt.AddDays(30);
                break;

            case "nonpersistent":
                session.IsPersistent = false;
                break;

            case "expiration-mismatch":
                session.ExpiresAt = session.ExpiresAt.AddDays(-1);
                break;
        }

        await fixture.Db.SaveChangesAsync();

        fixture.ClearSessionSelection();
        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/remembered-sessions/list",
            csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sessions = await response.Content
            .ReadFromJsonAsync<List<RememberedAccountSessionDto>>();

        Assert.NotNull(sessions);
        Assert.Empty(sessions);
    }
}
