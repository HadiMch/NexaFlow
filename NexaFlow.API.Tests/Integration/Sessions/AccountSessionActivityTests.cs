using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionActivityTests
{
    [Fact]
    public async Task Validate_UpdatesStaleActivityWithoutExtendingExpiration()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-stale");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(user.Id, null);

        session.CreatedAt = DateTime.UtcNow.AddHours(-1);
        session.LastSeenAt = DateTime.UtcNow.AddMinutes(-10);

        await db.SaveChangesAsync();

        var originalActivity = session.LastSeenAt;

        var before = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.True(await validation.IsValidAsync(
            session.Id, user.Id));

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.True(persisted.LastSeenAt > originalActivity);
        Assert.Equal(before.ExpiresAt, persisted.ExpiresAt);
    }

    [Fact]
    public async Task Validate_DoesNotUpdateRecentActivity()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-recent");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(user.Id, null);

        var before = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.True(await validation.IsValidAsync(
            session.Id, user.Id));

        var after = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(before.LastSeenAt, after.LastSeenAt);
    }

    [Fact]
    public async Task Activity_CannotModifyForeignOrRevokedSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("activity-owner");
        var other = await fixture.CreateUserAsync("activity-other");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var session = await creation.CreateAsync(owner.Id, null);

        session.CreatedAt = DateTime.UtcNow.AddHours(-1);
        session.LastSeenAt = DateTime.UtcNow.AddMinutes(-20);

        await db.SaveChangesAsync();

        var before = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        var activity = new AccountSessionActivityService(
            db,
            TimeProvider.System);

        await activity.RecordAsync(session.Id, other.Id);

        Assert.True(await revocation.RevokeAsync(
            owner.Id,
            session.Id,
            AccountSessionRevocationReasons.Logout));

        await activity.RecordAsync(session.Id, owner.Id);

        var after = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(before.LastSeenAt, after.LastSeenAt);
        Assert.NotNull(after.RevokedAt);
    }
}
