using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionSecurityInvalidationTests
{
    [Fact]
    public async Task SecurityInvalidation_RevokesOnlyTargetAccountSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("invalidate-owner");
        var other = await fixture.CreateUserAsync("invalidate-other");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var invalidation = scope.ServiceProvider
            .GetRequiredService<AccountVerificationInvalidationService>();

        var first = await creation.CreateAsync(owner.Id, null);
        var second = await creation.CreateAsync(owner.Id, null);
        var foreign = await creation.CreateAsync(other.Id, null);

        await using (var transaction =
            await db.Database.BeginTransactionAsync())
        {
            await invalidation.InvalidateAsync(owner.Id);
            await transaction.CommitAsync();
        }

        var sessions = await fixture.Db.AccountSessions
            .AsNoTracking()
            .Where(item =>
                item.Id == first.Id ||
                item.Id == second.Id ||
                item.Id == foreign.Id)
            .ToListAsync();

        var owned = sessions
            .Where(item => item.UserId == owner.Id)
            .ToList();

        Assert.Equal(2, owned.Count);

        Assert.All(owned, session =>
        {
            Assert.NotNull(session.RevokedAt);

            Assert.Equal(
                AccountSessionRevocationReasons.SecurityChange,
                session.RevocationReason);
        });

        Assert.Null(sessions.Single(
            item => item.Id == foreign.Id).RevokedAt);
    }

    [Fact]
    public async Task SecurityInvalidation_RollbackPreservesSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("invalidate-rollback");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var invalidation = scope.ServiceProvider
            .GetRequiredService<AccountVerificationInvalidationService>();

        var session = await creation.CreateAsync(user.Id, null);

        await using (var transaction =
            await db.Database.BeginTransactionAsync())
        {
            await invalidation.InvalidateAsync(user.Id);

            await transaction.RollbackAsync();
        }

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Null(persisted.RevokedAt);
        Assert.Null(persisted.RevocationReason);
    }

    [Fact]
    public async Task SecurityInvalidation_PreservesExistingRevocationReason()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("invalidate-existing");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var invalidation = scope.ServiceProvider
            .GetRequiredService<AccountVerificationInvalidationService>();

        var session = await creation.CreateAsync(user.Id, null);

        Assert.True(await revocation.RevokeAsync(
            user.Id,
            session.Id,
            AccountSessionRevocationReasons.Logout));

        var before = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        await using (var transaction =
            await db.Database.BeginTransactionAsync())
        {
            await invalidation.InvalidateAsync(user.Id);
            await transaction.CommitAsync();
        }

        var after = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(before.RevokedAt, after.RevokedAt);
        Assert.Equal(
            AccountSessionRevocationReasons.Logout,
            after.RevocationReason);
    }
}
