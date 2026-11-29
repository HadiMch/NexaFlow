using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSessionAuditedRevocationHardeningTests
{
    [Fact]
    public async Task Revoke_AuditPersistenceFailure_RollsBackSessionRevocation()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("audit-rollback");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var session = await creation.CreateAsync(user.Id, null);

        fixture.SecurityEventFailure.FailNextWrite();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => revocation.RevokeAsync(
                user.Id,
                session.Id,
                AccountSessionRevocationReasons.UserRequested));

        fixture.Db.ChangeTracker.Clear();

        var persistedSession = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Null(persistedSession.RevokedAt);

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task RevokeOthers_AuditPersistenceFailure_RollsBackAllSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("audit-bulk-rollback");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var current = await creation.CreateAsync(user.Id, null);
        var first = await creation.CreateAsync(user.Id, null);
        var second = await creation.CreateAsync(user.Id, null);

        fixture.SecurityEventFailure.FailNextWrite();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => revocation.RevokeOthersAsync(
                user.Id,
                current.Id));

        fixture.Db.ChangeTracker.Clear();

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(3, sessions.Count);
        Assert.All(sessions, item => Assert.Null(item.RevokedAt));

        Assert.Contains(sessions, item => item.Id == current.Id);
        Assert.Contains(sessions, item => item.Id == first.Id);
        Assert.Contains(sessions, item => item.Id == second.Id);

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task ConcurrentAuditedRevocation_RecordsExactlyOneEvent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("audit-concurrent");

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var creation = firstScope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var first = firstScope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var session = await creation.CreateAsync(user.Id, null);

        var results = await Task.WhenAll(
            first.RevokeAsync(
                user.Id,
                session.Id,
                AccountSessionRevocationReasons.Logout),

            second.RevokeAsync(
                user.Id,
                session.Id,
                AccountSessionRevocationReasons.UserRequested));

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        fixture.Db.ChangeTracker.Clear();

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.SessionId == session.Id)
            .ToListAsync();

        var auditEvent = Assert.Single(events);

        Assert.Contains(
            auditEvent.Type,
            new[]
            {
                AccountSecurityEventType.SignedOut,
                AccountSecurityEventType.SessionRevoked
            });

        var persistedSession = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.NotNull(persistedSession.RevokedAt);
    }
}