using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSessionAuditTests
{
    [Theory]
    [InlineData(
        AccountSessionRevocationReasons.Logout,
        AccountSecurityEventType.SignedOut)]
    [InlineData(
        AccountSessionRevocationReasons.UserRequested,
        AccountSecurityEventType.SessionRevoked)]
    public async Task Revoke_RecordsCorrectSecurityEvent(
        string reason,
        AccountSecurityEventType type)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("audit-revoke");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var session = await creation.CreateAsync(user.Id, null);

        Assert.True(await revocation.RevokeAsync(
            user.Id, session.Id, reason));

        Assert.False(await revocation.RevokeAsync(
            user.Id, session.Id, reason));

        var item = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(record => record.UserId == user.Id);

        Assert.Equal(type, item.Type);
        Assert.Equal(session.Id, item.SessionId);
    }

    [Fact]
    public async Task Revoke_ForeignSessionProducesNoEvent()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("audit-owner");
        var other = await fixture.CreateUserAsync("audit-other");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var session = await creation.CreateAsync(owner.Id, null);

        Assert.False(await revocation.RevokeAsync(
            other.Id,
            session.Id,
            AccountSessionRevocationReasons.UserRequested));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(record =>
                record.UserId == owner.Id ||
                record.UserId == other.Id));

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(record => record.Id == session.Id);

        Assert.Null(persisted.RevokedAt);
    }

    [Fact]
    public async Task RevokeOthers_RecordsAffectedSessionCount()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("audit-bulk");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionAuditedRevocationService>();

        var current = await creation.CreateAsync(user.Id, null);

        await creation.CreateAsync(user.Id, null);
        await creation.CreateAsync(user.Id, null);

        Assert.Equal(2, await revocation.RevokeOthersAsync(
            user.Id, current.Id));

        Assert.Equal(0, await revocation.RevokeOthersAsync(
            user.Id, current.Id));

        var item = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(record => record.UserId == user.Id);

        Assert.Equal(
            AccountSecurityEventType.OtherSessionsRevoked,
            item.Type);

        Assert.Equal(2, item.AffectedSessionCount);
        Assert.Equal(current.Id, item.SessionId);

        Assert.Equal(1, await fixture.Db.AccountSessions
            .CountAsync(record =>
                record.UserId == user.Id &&
                record.RevokedAt == null));
    }
}
