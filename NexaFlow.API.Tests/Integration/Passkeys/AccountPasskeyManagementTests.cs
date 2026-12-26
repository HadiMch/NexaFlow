using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyManagementTests
{
    private static AccountPasskey CreatePasskey(
        string userId,
        string name,
        byte credentialByte,
        DateTimeOffset? revokedAt = null)
    {
        return new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = [credentialByte, .. Guid.NewGuid().ToByteArray()],
            PublicKey = [1, 2, 3, 4],
            AaGuid = Guid.NewGuid(),
            Name = name,
            Transports = "[]",
            CreatedAt = DateTimeOffset.UtcNow,
            RevokedAt = revokedAt
        };
    }

    private static async Task<bool> RevokeAsync(
        AuthenticationTestFixture fixture,
        string userId,
        Guid passkeyId)
    {
        using var scope = fixture.CreateIndependentScope();

        return await scope.ServiceProvider
            .GetRequiredService<AccountPasskeyManagementService>()
            .RevokeAsync(userId, passkeyId, CancellationToken.None);
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyActivePasskeysBelongingToAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-list-owner");
        var other = await fixture.CreateUserAsync("passkey-list-other");

        var first = CreatePasskey(owner.Id, "Laptop", 11);
        var second = CreatePasskey(owner.Id, "Phone", 12);
        var revoked = CreatePasskey(
            owner.Id, "Old device", 13, DateTimeOffset.UtcNow);
        var foreign = CreatePasskey(other.Id, "Other account", 14);

        fixture.Db.Set<AccountPasskey>().AddRange(
            first, second, revoked, foreign);

        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountPasskeyManagementService>()
            .ListAsync(owner.Id, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, x => x.Id == first.Id);
        Assert.Contains(result, x => x.Id == second.Id);
        Assert.DoesNotContain(result, x => x.Id == revoked.Id);
        Assert.DoesNotContain(result, x => x.Id == foreign.Id);
    }

    [Fact]
    public async Task RevokeAsync_RevokesOwnedActivePasskey()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-revoke-owner");
        var passkey = CreatePasskey(owner.Id, "Laptop", 21);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.True(await RevokeAsync(
            fixture, owner.Id, passkey.Id));

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_RejectsPasskeyOwnedByAnotherAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-foreign-owner");
        var attacker = await fixture.CreateUserAsync("passkey-foreign-user");

        var passkey = CreatePasskey(owner.Id, "Laptop", 31);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RevokeAsync(
            fixture, attacker.Id, passkey.Id));

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_RejectsAlreadyRevokedPasskey()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-repeated-owner");

        var passkey = CreatePasskey(
            owner.Id,
            "Laptop",
            41,
            DateTimeOffset.UtcNow);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RevokeAsync(
            fixture, owner.Id, passkey.Id));
    }

    [Fact]
    public async Task RevokeAsync_RejectsEmptyIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-empty-owner");

        Assert.False(await RevokeAsync(
            fixture, owner.Id, Guid.Empty));
    }

    [Fact]
    public async Task RevokeAsync_ConcurrentRequestsOnlyRevokeOnce()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-concurrent-owner");
        var passkey = CreatePasskey(owner.Id, "Laptop", 51);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        var results = await Task.WhenAll(
            RevokeAsync(fixture, owner.Id, passkey.Id),
            RevokeAsync(fixture, owner.Id, passkey.Id));

        Assert.Single(results, x => x);
        Assert.Single(results, x => !x);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_WritesAuditOnlyWhenMutationSucceeds()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-audit-owner");
        var attacker = await fixture.CreateUserAsync("passkey-audit-attacker");

        var passkey = CreatePasskey(owner.Id, "Laptop", 61);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RevokeAsync(
            fixture, attacker.Id, passkey.Id));

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x => x.UserId == owner.Id)
            .ToListAsync());

        Assert.True(await RevokeAsync(
            fixture, owner.Id, passkey.Id));

        Assert.False(await RevokeAsync(
            fixture, owner.Id, passkey.Id));

        var events = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .Where(x => x.UserId == owner.Id)
            .ToListAsync();

        var audit = Assert.Single(events);

        Assert.Equal(
            AccountSecurityEventType.PasskeyRevoked,
            audit.Type);
    }


    [Fact]
    public async Task RenameAsync_WritesAuditEventAndPersistsTrimmedName()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-audit");

        var passkey = CreatePasskey(owner.Id, "Old laptop", 62);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountPasskeyManagementService>();

        Assert.True(await service.RenameAsync(
            owner.Id,
            passkey.Id,
            "  Personal laptop  ",
            CancellationToken.None));

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("Personal laptop", stored.Name);

        var audit = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(x =>
                x.UserId == owner.Id &&
                x.Type == AccountSecurityEventType.PasskeyRenamed);

        Assert.Equal(owner.Id, audit.UserId);
    }

}
