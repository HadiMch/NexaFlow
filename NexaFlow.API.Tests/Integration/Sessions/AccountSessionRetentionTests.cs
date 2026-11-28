using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionRetentionTests
{
    [Theory]
    [InlineData(45, false, true)]
    [InlineData(45, true, true)]
    [InlineData(10, false, false)]
    [InlineData(10, true, false)]
    public async Task Cleanup_RespectsRetentionPeriod(
        int ageDays,
        bool revoked,
        bool shouldDelete)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-retention");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountSessionRetentionService>();

        var session = await creation.CreateAsync(user.Id, null);

        session.CreatedAt = DateTime.UtcNow.AddDays(-ageDays);
        session.LastSeenAt = session.CreatedAt;
        session.ExpiresAt = session.CreatedAt.AddHours(8);

        if (revoked)
        {
            session.RevokedAt = session.CreatedAt.AddHours(1);
            session.RevocationReason =
                AccountSessionRevocationReasons.Logout;
        }

        await db.SaveChangesAsync();

        await retention.DeleteObsoleteAsync();

        var exists = await fixture.Db.AccountSessions
            .AsNoTracking()
            .AnyAsync(item => item.Id == session.Id);

        Assert.Equal(!shouldDelete, exists);
    }

    [Fact]
    public async Task Cleanup_PreservesActiveSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("retention-active");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountSessionRetentionService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var session = await creation.CreateAsync(user.Id, null);

        await retention.DeleteObsoleteAsync();

        Assert.True(await validation.IsValidAsync(
            session.Id,
            user.Id));
    }
}
