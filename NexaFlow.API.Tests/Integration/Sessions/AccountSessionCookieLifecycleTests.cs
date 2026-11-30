using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionCookieLifecycleTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("revoked")]
    [InlineData("deleted")]
    public async Task Cookie_RejectsUnavailableServerSession(
        string state)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("cookie-lifecycle");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var cookie = login.Headers
            .GetValues("Set-Cookie")
            .Single(item => item.StartsWith(
                "__Host-NexaFlow.Auth.",
                StringComparison.Ordinal))
            .Split(';', 2)[0];

        var session = await fixture.Db.AccountSessions
            .SingleAsync(item => item.UserId == user.Id);

        using var replayClient = fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, cookie));

        switch (state)
        {
            case "expired":
                session.CreatedAt = DateTime.UtcNow.AddHours(-10);
                session.LastSeenAt = session.CreatedAt;
                session.ExpiresAt = session.CreatedAt.AddHours(8);
                break;

            case "revoked":
                session.RevokedAt = DateTime.UtcNow;
                session.RevocationReason = "user_requested";
                break;

            case "deleted":
                fixture.Db.AccountSessions.Remove(session);
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported session state.");
        }

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, cookie));
    }

    private static async Task<HttpStatusCode> ReplayAsync(
        HttpClient client,
        string cookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        AuthenticationCookieReplayHelper.Attach(request.Headers, cookie);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }
}
