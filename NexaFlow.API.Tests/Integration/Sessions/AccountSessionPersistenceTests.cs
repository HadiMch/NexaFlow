using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionPersistenceTests
{
    [Fact]
    public async Task Create_PersistsSessionWithFixedLifetime()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-create");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var session = await service.CreateAsync(
            user.Id,
            "Test Browser");

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal(user.Id, session.UserId);
        Assert.Equal(session.CreatedAt, session.LastSeenAt);
        Assert.Equal(
            TimeSpan.FromHours(8),
            session.ExpiresAt - session.CreatedAt);

        Assert.Null(session.RevokedAt);
        Assert.Null(session.RevocationReason);

        var persisted = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(user.Id, persisted.UserId);
        Assert.Equal("Test Browser", persisted.UserAgent);
    }

    [Fact]
    public async Task Create_GeneratesIndependentSessionIdentifiers()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-distinct");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var first = await service.CreateAsync(user.Id, null);
        var second = await service.CreateAsync(user.Id, null);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task Validate_RejectsForeignAndUnknownSessions()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("session-owner");
        var other = await fixture.CreateUserAsync("session-other");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(owner.Id, null);

        Assert.True(await validation.IsValidAsync(
            session.Id, owner.Id));

        Assert.False(await validation.IsValidAsync(
            session.Id, other.Id));

        Assert.False(await validation.IsValidAsync(
            Guid.NewGuid(), owner.Id));

        Assert.False(await validation.IsValidAsync(
            Guid.Empty, owner.Id));

        Assert.False(await validation.IsValidAsync(
            session.Id, ""));
    }

    [Fact]
    public async Task Validate_RejectsExpiredSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-expired");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var session = await creation.CreateAsync(user.Id, null);

        session.CreatedAt = DateTime.UtcNow.AddHours(-10);
        session.LastSeenAt = session.CreatedAt;
        session.ExpiresAt = session.CreatedAt.AddHours(8);

        await db.SaveChangesAsync();

        Assert.False(await validation.IsValidAsync(
            session.Id, user.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public async Task Create_NormalizesEmptyUserAgent(string? value)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-agent");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var session = await service.CreateAsync(user.Id, value);

        Assert.Null(session.UserAgent);
    }

    [Fact]
    public async Task Create_LimitsAndSanitizesUserAgent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-agent-long");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var value = "\r\n\t" + new string('A', 1000);

        var session = await service.CreateAsync(user.Id, value);

        Assert.Equal(new string('A', 512), session.UserAgent);
    }
}
