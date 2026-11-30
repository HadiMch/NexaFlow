using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AccountSessionStaleCookieTests
{
    [Fact]
    public async Task FindStaleAsync_ReturnsRevokedSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("stale-revoked");

        var now = DateTime.UtcNow;
        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-2), now.AddHours(2),
            now.AddHours(-2), now, "user_logout");

        var result = await FindStaleAsync(fixture, session.Id);

        Assert.Equal([session.Id], result);
    }

    [Fact]
    public async Task FindStaleAsync_ReturnsExpiredSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("stale-expired");

        var now = DateTime.UtcNow;
        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-2), now.AddMinutes(-1),
            now.AddHours(-2));

        var result = await FindStaleAsync(fixture, session.Id);

        Assert.Equal([session.Id], result);
    }

    [Fact]
    public async Task FindStaleAsync_ReturnsMissingSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        var missingId = Guid.NewGuid();

        var result = await FindStaleAsync(fixture, missingId);

        Assert.Equal([missingId], result);
    }

    [Fact]
    public async Task FindStaleAsync_ReturnsFutureCreatedSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("stale-future");

        var now = DateTime.UtcNow;
        var createdAt = now.AddMinutes(5);

        var session = await AddSessionAsync(
            fixture, user, createdAt, now.AddHours(1), createdAt);

        var result = await FindStaleAsync(fixture, session.Id);

        Assert.Equal([session.Id], result);
    }

    [Fact]
    public async Task FindStaleAsync_PreservesActiveSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        var user = await fixture.CreateUserAsync("stale-active");

        var now = DateTime.UtcNow;

        var session = await AddSessionAsync(
            fixture, user, now.AddHours(-1), now.AddHours(1),
            now.AddHours(-1));

        var result = await FindStaleAsync(fixture, session.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task FindStaleAsync_DeduplicatesSessionIdentifiers()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var result = await FindStaleAsync(
            fixture, first, first, second, second);

        Assert.Equal(2, result.Count);
        Assert.Contains(first, result);
        Assert.Contains(second, result);
    }

    [Fact]
    public async Task FindStaleAsync_IgnoresEmptyIdentifiers()
    {
        await using var fixture = new AuthenticationTestFixture();

        var missingId = Guid.NewGuid();

        var result = await FindStaleAsync(
            fixture, Guid.Empty, missingId, Guid.Empty);

        Assert.Equal([missingId], result);
        Assert.DoesNotContain(Guid.Empty, result);
    }

    [Fact]
    public async Task FindStaleAsync_ReturnsEmptyForEmptyInput()
    {
        await using var fixture = new AuthenticationTestFixture();

        var result = await FindStaleAsync(fixture);

        Assert.Empty(result);
    }

    private static async Task<IReadOnlyCollection<Guid>> FindStaleAsync(
        AuthenticationTestFixture fixture,
        params Guid[] sessionIds)
    {
        var service = new AccountSessionStaleCookieService(
            fixture.Db,
            TimeProvider.System);

        return await service.FindStaleAsync(sessionIds);
    }

    private static async Task<AccountSession> AddSessionAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user,
        DateTime createdAt,
        DateTime expiresAt,
        DateTime lastSeenAt,
        DateTime? revokedAt = null,
        string? revocationReason = null)
    {
        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
            LastSeenAt = lastSeenAt,
            RevokedAt = revokedAt,
            RevocationReason = revocationReason
        };

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        return session;
    }
}
