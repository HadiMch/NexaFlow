using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountPersistentSessionActivityTests
{
    [Fact]
    public async Task Validate_DoesNotExtendAbsoluteExpiration()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("persistent-activity");

        using var scope = fixture.CreateIndependentScope();

        var creation = scope.ServiceProvider
            .GetRequiredService<AccountSessionCreationService>();

        var validation = scope.ServiceProvider
            .GetRequiredService<AccountSessionValidationService>();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var session = await creation.CreateAsync(
            user.Id, null, isPersistent: true);

        session.CreatedAt = DateTime.UtcNow.AddDays(-10);
        session.LastSeenAt = session.CreatedAt;
        session.ExpiresAt = session.CreatedAt.AddDays(30);

        await db.SaveChangesAsync();

        var original = await db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.True(
            await validation.IsValidAsync(session.Id, user.Id));

        var persisted = await db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == session.Id);

        Assert.Equal(original.ExpiresAt, persisted.ExpiresAt);
        Assert.Equal(original.CreatedAt, persisted.CreatedAt);
        Assert.True(persisted.LastSeenAt > original.LastSeenAt);
        Assert.True(persisted.IsPersistent);
    }
}
