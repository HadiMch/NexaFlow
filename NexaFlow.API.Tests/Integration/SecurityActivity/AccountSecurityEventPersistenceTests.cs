using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityEventPersistenceTests
{
    [Theory]
    [InlineData(AccountSecurityEventType.SignInSucceeded)]
    [InlineData(AccountSecurityEventType.SignInFailed)]
    [InlineData(AccountSecurityEventType.SignedOut)]
    [InlineData(AccountSecurityEventType.SessionRevoked)]
    [InlineData(AccountSecurityEventType.OtherSessionsRevoked)]
    [InlineData(AccountSecurityEventType.PasswordChanged)]
    [InlineData(AccountSecurityEventType.PasswordResetCompleted)]
    [InlineData(AccountSecurityEventType.EmailChanged)]
    [InlineData(AccountSecurityEventType.AccountLocked)]
    [InlineData(AccountSecurityEventType.ExternalLoginLinked)]
    [InlineData(AccountSecurityEventType.ExternalLoginUnlinked)]
    public async Task Writer_PersistsSupportedEventTypes(
        AccountSecurityEventType type)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("security-event");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var item = writer.Add(
            user.Id,
            type,
            affectedSessionCount:
                type == AccountSecurityEventType.OtherSessionsRevoked
                    ? 2
                    : null,
            lockoutEnd:
                type == AccountSecurityEventType.AccountLocked
                    ? DateTimeOffset.UtcNow.AddMinutes(15)
                    : null);

        await db.SaveChangesAsync();

        var persisted = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(record => record.Id == item.Id);

        Assert.Equal(user.Id, persisted.UserId);
        Assert.Equal(type, persisted.Type);
        Assert.NotEqual(Guid.Empty, persisted.Id);
        Assert.NotEqual(default, persisted.OccurredAt);

        Assert.Equal(
            item.AffectedSessionCount,
            persisted.AffectedSessionCount);

        var expectedLockoutEnd = item.LockoutEnd;

        if (expectedLockoutEnd.HasValue)
        {
            var utcTicks = expectedLockoutEnd.Value.UtcDateTime.Ticks;

            expectedLockoutEnd = new DateTimeOffset(
                utcTicks - utcTicks % 10,
                TimeSpan.Zero);
        }

        Assert.Equal(expectedLockoutEnd, persisted.LockoutEnd);
    }

    [Fact]
    public async Task Writer_DoesNotCommitIndependently()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("event-uncommitted");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var item = writer.Add(
            user.Id,
            AccountSecurityEventType.PasswordChanged);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(record => record.Id == item.Id));

        await db.SaveChangesAsync();

        Assert.True(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(record => record.Id == item.Id));
    }

    [Fact]
    public async Task Writer_TransactionRollbackRemovesEvent()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("event-rollback");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Guid eventId;

        await using (var transaction =
            await db.Database.BeginTransactionAsync())
        {
            var item = writer.Add(
                user.Id,
                AccountSecurityEventType.EmailChanged);

            eventId = item.Id;

            await db.SaveChangesAsync();

            await transaction.RollbackAsync();
        }

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(record => record.Id == eventId));
    }
}
