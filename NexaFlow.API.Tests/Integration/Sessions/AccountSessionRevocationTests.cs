using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionRevocationTests
{
    [Fact]
    public async Task Revoke_RejectsForeignAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("revoke-owner");
        var other = await fixture.CreateUserAsync("revoke-other");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(owner.Id, null);

        Assert.False(await revocation.RevokeAsync(
            other.Id,
            session.Id,
            AccountSessionRevocationReasons.UserRequested));

        Assert.True(await validation.IsValidAsync(
            session.Id, owner.Id));
    }

    [Fact]
    public async Task Revoke_InvalidatesOnlySelectedSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("revoke-selected");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var first = await creation.CreateAsync(user.Id, null);
        var second = await creation.CreateAsync(user.Id, null);

        Assert.True(await revocation.RevokeAsync(
            user.Id,
            first.Id,
            AccountSessionRevocationReasons.Logout));

        Assert.False(await validation.IsValidAsync(first.Id, user.Id));
        Assert.True(await validation.IsValidAsync(second.Id, user.Id));
    }

    [Fact]
    public async Task Revoke_RepeatedRequestPreservesOriginalReason()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("revoke-repeat");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var session = await creation.CreateAsync(user.Id, null);

        Assert.True(await revocation.RevokeAsync(
            user.Id,
            session.Id,
            AccountSessionRevocationReasons.Logout));

        var original = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.False(await revocation.RevokeAsync(
            user.Id,
            session.Id,
            AccountSessionRevocationReasons.UserRequested));

        var current = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(original.RevokedAt, current.RevokedAt);
        Assert.Equal(
            AccountSessionRevocationReasons.Logout,
            current.RevocationReason);
    }

    [Fact]
    public async Task RevokeOthers_PreservesCurrentAndForeignSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("bulk-owner");
        var other = await fixture.CreateUserAsync("bulk-other");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var current = await creation.CreateAsync(owner.Id, null);
        var first = await creation.CreateAsync(owner.Id, null);
        var second = await creation.CreateAsync(owner.Id, null);
        var foreign = await creation.CreateAsync(other.Id, null);

        var count = await revocation.RevokeAllAsync(
            owner.Id,
            AccountSessionRevocationReasons.RevokeOthers,
            current.Id);

        Assert.Equal(2, count);

        Assert.True(await validation.IsValidAsync(current.Id, owner.Id));
        Assert.False(await validation.IsValidAsync(first.Id, owner.Id));
        Assert.False(await validation.IsValidAsync(second.Id, owner.Id));
        Assert.True(await validation.IsValidAsync(foreign.Id, other.Id));
    }

    [Fact]
    public async Task ConcurrentRevocation_OnlyOneRequestSucceeds()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("revoke-concurrent");

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var creation = firstScope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var first = firstScope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var second = secondScope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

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
    }
}
