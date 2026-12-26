using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingSessionLifecycleTests
{
    private static AccountSession CreateSession(
        string userId)
    {
        var now = DateTime.UtcNow;

        return new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now.AddMinutes(-5),
            LastSeenAt = now.AddMinutes(-1),
            ExpiresAt = now.AddHours(1),
            IsPersistent = false
        };
    }

    [Fact]
    public async Task ActiveSession_IsAuthorized()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var session = CreateSession(fixture.Scope.UserId);

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System);

        Assert.True(await service.IsAuthorizedAsync(
            session.Id, fixture.Scope.UserId));
    }

    [Fact]
    public async Task RevokedSession_LosesAuthorization()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var session = CreateSession(fixture.Scope.UserId);

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System);

        Assert.True(await service.IsAuthorizedAsync(
            session.Id, fixture.Scope.UserId));

        await fixture.Db.AccountSessions
            .Where(item => item.Id == session.Id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(
                    item => item.RevokedAt,
                    (DateTime?)DateTime.UtcNow)
                .SetProperty(
                    item => item.RevocationReason,
                    "TestRevocation"));

        Assert.False(await service.IsAuthorizedAsync(
            session.Id, fixture.Scope.UserId));
    }

    [Fact]
    public async Task ExpiredSession_IsRejected()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var session = CreateSession(fixture.Scope.UserId);

        session.CreatedAt = DateTime.UtcNow.AddHours(-2);
        session.LastSeenAt = DateTime.UtcNow.AddHours(-2);
        session.ExpiresAt = DateTime.UtcNow.AddHours(-1);

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System);

        Assert.False(await service.IsAuthorizedAsync(
            session.Id, fixture.Scope.UserId));
    }

    [Fact]
    public async Task SessionCannotAuthorizeAnotherAccount()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var session = CreateSession(fixture.Scope.UserId);

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System);

        Assert.False(await service.IsAuthorizedAsync(
            session.Id, Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task ValidationDoesNotUpdateSessionActivity()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var session = CreateSession(fixture.Scope.UserId);

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();

        var originalActivity = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.Id == session.Id)
            .Select(item => item.LastSeenAt)
            .SingleAsync();

        var service =
            new AiStreamingSessionAuthorizationService(
                fixture.Db, TimeProvider.System);

        Assert.True(await service.IsAuthorizedAsync(
            session.Id, fixture.Scope.UserId));

        var activity = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.Id == session.Id)
            .Select(item => item.LastSeenAt)
            .SingleAsync();

        Assert.Equal(originalActivity, activity);
    }
}
