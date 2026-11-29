using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityEventRetentionTests
{
    [Theory]
    [InlineData(91, true)]
    [InlineData(89, false)]
    [InlineData(1, false)]
    public async Task Retention_RespectsEventAge(
        int age,
        bool shouldDelete)
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-retention");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventRetentionService>();

        var item = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded);

        item.OccurredAt = DateTime.UtcNow.AddDays(-age);

        await db.SaveChangesAsync();

        await retention.DeleteObsoleteAsync();

        var exists = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(record => record.Id == item.Id);

        Assert.Equal(!shouldDelete, exists);
    }

    [Fact]
    public async Task Retention_DeletesExactlyNinetyDayOldEvents()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("retention-boundary");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var now = new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
        var cutoff = now.UtcDateTime.Subtract(
            AccountSecurityEventRetentionService.RetentionPeriod);

        var boundary = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded);

        boundary.OccurredAt = cutoff;

        var newer = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded);

        newer.OccurredAt = cutoff.AddMicroseconds(1);

        await db.SaveChangesAsync();

        var retention = new AccountSecurityEventRetentionService(
            db,
            new FixedTimeProvider(now));

        var deleted = await retention.DeleteObsoleteAsync();
        Assert.True(deleted >= 1);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item => item.Id == boundary.Id));

        Assert.True(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item => item.Id == newer.Id));
    }

    [Fact]
    public async Task Retention_MultipleBatchesAreIdempotent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("retention-multiple");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventRetentionService>();

        var count = AccountSecurityEventRetentionService.BatchSize;

        for (var index = 0; index < count + 5; index++)
        {
            var item = writer.Add(
                user.Id,
                AccountSecurityEventType.SignInSucceeded);

            item.OccurredAt = DateTime.UtcNow.AddDays(-91);
        }

        await db.SaveChangesAsync();

        Assert.Equal(count, await retention.DeleteObsoleteAsync());
        Assert.Equal(5, await retention.DeleteObsoleteAsync());
        Assert.Equal(0, await retention.DeleteObsoleteAsync());

        Assert.Equal(0, await fixture.Db.AccountSecurityEvents
            .CountAsync(item => item.UserId == user.Id));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
    [Fact]
    public async Task Retention_LimitsDeletionBatch()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("activity-batch");

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var retention = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventRetentionService>();

        var count = AccountSecurityEventRetentionService.BatchSize;

        for (var index = 0; index < count + 5; index++)
        {
            var item = writer.Add(
                user.Id,
                AccountSecurityEventType.SignInSucceeded);

            item.OccurredAt = DateTime.UtcNow.AddDays(-91);
        }

        await db.SaveChangesAsync();

        Assert.Equal(count, await retention.DeleteObsoleteAsync());

        Assert.Equal(5, await fixture.Db.AccountSecurityEvents
            .CountAsync(item => item.UserId == user.Id));
    }
}
