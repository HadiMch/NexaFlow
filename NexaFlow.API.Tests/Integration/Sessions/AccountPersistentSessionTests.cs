using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountPersistentSessionTests
{
    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 720)]
    public async Task Create_PersistsRequestedLifetime(
        bool isPersistent,
        int expectedHours)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-lifetime");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var session = await creation.CreateAsync(
            user.Id,
            "Test Browser",
            isPersistent: isPersistent);

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(isPersistent, persisted.IsPersistent);

        Assert.Equal(
            TimeSpan.FromHours(expectedHours),
            persisted.ExpiresAt - persisted.CreatedAt);

        Assert.Null(persisted.RevokedAt);
        Assert.Null(persisted.RevocationReason);
    }

    [Fact]
    public async Task Create_DefaultSessionIsNotPersistent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-default");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var session = await creation.CreateAsync(user.Id, null);

        Assert.False(session.IsPersistent);

        Assert.Equal(
            TimeSpan.FromHours(8),
            session.ExpiresAt - session.CreatedAt);
    }

    [Fact]
    public async Task Create_PersistenceIsIndependentBetweenSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-independent");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var persistent = await creation.CreateAsync(
            user.Id, null, isPersistent: true);

        var temporary = await creation.CreateAsync(user.Id, null);

        Assert.NotEqual(persistent.Id, temporary.Id);
        Assert.True(persistent.IsPersistent);
        Assert.False(temporary.IsPersistent);
    }
}
