using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyRenameTests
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

    private static async Task<bool> RenameAsync(
        AuthenticationTestFixture fixture,
        string userId,
        Guid passkeyId,
        string name)
    {
        using var scope = fixture.CreateIndependentScope();

        return await scope.ServiceProvider
            .GetRequiredService<AccountPasskeyManagementService>()
            .RenameAsync(
                userId,
                passkeyId,
                name,
                CancellationToken.None);
    }

    [Fact]
    public async Task RenameAsync_UpdatesOwnedActivePasskey()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-owner");
        var passkey = CreatePasskey(user.Id, "Old name", 81);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.True(await RenameAsync(
            fixture, user.Id, passkey.Id, "New laptop"));

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("New laptop", stored.Name);
        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task RenameAsync_TrimsWhitespace()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-trim");
        var passkey = CreatePasskey(user.Id, "Old name", 82);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.True(await RenameAsync(
            fixture, user.Id, passkey.Id, "  Work laptop  "));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("Work laptop", stored.Name);
    }

    [Fact]
    public async Task RenameAsync_RejectsForeignAccountPasskey()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-owner2");
        var attacker = await fixture.CreateUserAsync("passkey-rename-attacker");

        var passkey = CreatePasskey(owner.Id, "Private laptop", 83);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RenameAsync(
            fixture, attacker.Id, passkey.Id, "Attacker device"));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("Private laptop", stored.Name);
    }

    [Fact]
    public async Task RenameAsync_RejectsRevokedPasskey()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-revoked");

        var passkey = CreatePasskey(
            user.Id,
            "Revoked device",
            84,
            DateTimeOffset.UtcNow);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RenameAsync(
            fixture, user.Id, passkey.Id, "New name"));
    }

    [Fact]
    public async Task RenameAsync_RejectsEmptyName()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-empty");
        var passkey = CreatePasskey(user.Id, "Original", 85);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RenameAsync(
            fixture, user.Id, passkey.Id, "   "));
    }

    [Fact]
    public async Task RenameAsync_RejectsNameLongerThan100Characters()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-long");
        var passkey = CreatePasskey(user.Id, "Original", 86);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        Assert.False(await RenameAsync(
            fixture, user.Id, passkey.Id, new string('A', 101)));
    }

    [Fact]
    public async Task RenameAsync_RejectsEmptyPasskeyId()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("passkey-rename-id");

        Assert.False(await RenameAsync(
            fixture, user.Id, Guid.Empty, "New name"));
    }
}
