using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionReadServiceTests
{
    [Fact]
    public async Task List_ExcludesExpiredRevokedAndForeignSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("read-owner");
        var other = await fixture.CreateUserAsync("read-other");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var revocation = scope.ServiceProvider
            .GetRequiredService<AccountSessionRevocationService>();

        var read = scope.ServiceProvider
            .GetRequiredService<AccountSessionReadService>();

        var current = await creation.CreateAsync(owner.Id, "Current");
        var active = await creation.CreateAsync(owner.Id, "Active");
        var expired = await creation.CreateAsync(owner.Id, "Expired");
        var revoked = await creation.CreateAsync(owner.Id, "Revoked");

        await creation.CreateAsync(other.Id, "Foreign");

        expired.CreatedAt = DateTime.UtcNow.AddHours(-10);
        expired.LastSeenAt = expired.CreatedAt;
        expired.ExpiresAt = expired.CreatedAt.AddHours(8);

        await db.SaveChangesAsync();

        Assert.True(await revocation.RevokeAsync(
            owner.Id,
            revoked.Id,
            AccountSessionRevocationReasons.UserRequested));

        var sessions = await read.ListAsync(
            owner.Id,
            current.Id);

        Assert.Equal(2, sessions.Count);

        Assert.Equal(current.Id, sessions[0].Id);
        Assert.True(sessions[0].IsCurrent);

        Assert.Equal(active.Id, sessions[1].Id);
        Assert.False(sessions[1].IsCurrent);
    }

    [Fact]
    public async Task List_ReturnsEmptyWhenAccountHasNoSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("read-empty");

        using var scope = fixture.CreateIndependentScope();

        var read = scope.ServiceProvider
            .GetRequiredService<AccountSessionReadService>();

        var sessions = await read.ListAsync(
            user.Id,
            Guid.NewGuid());

        Assert.Empty(sessions);
    }
}
