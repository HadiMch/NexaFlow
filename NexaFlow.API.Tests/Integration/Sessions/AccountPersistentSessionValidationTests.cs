using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountPersistentSessionValidationTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(29, true)]
    [InlineData(31, false)]
    public async Task Validate_EnforcesPersistentExpiration(
        int ageInDays,
        bool expected)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-expiration");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var session = await creation.CreateAsync(
            user.Id, null, isPersistent: true);

        session.CreatedAt = DateTime.UtcNow.AddDays(-ageInDays);
        session.LastSeenAt = session.CreatedAt;
        session.ExpiresAt = session.CreatedAt.AddDays(30);

        await db.SaveChangesAsync();

        Assert.Equal(
            expected,
            await validation.IsValidAsync(session.Id, user.Id));
    }

    [Fact]
    public async Task Validate_RejectsRevokedPersistentSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-revoked");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var session = await creation.CreateAsync(
            user.Id, null, isPersistent: true);

        session.RevokedAt = DateTime.UtcNow;
        session.RevocationReason = "Logout";

        await db.SaveChangesAsync();

        Assert.False(
            await validation.IsValidAsync(session.Id, user.Id));
    }

    [Fact]
    public async Task Validate_RejectsForeignPersistentSession()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("persistent-owner");
        var other = await fixture.CreateUserAsync("persistent-other");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(
            owner.Id, null, isPersistent: true);

        Assert.False(
            await validation.IsValidAsync(session.Id, other.Id));
    }
}
