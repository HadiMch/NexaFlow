using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountLockoutEventServiceTests
{
    private static AccountLockoutEventService GetService(
        AuthenticationTestFixture fixture,
        out IServiceScope scope)
    {
        scope = fixture.CreateIndependentScope();

        return scope.ServiceProvider
            .GetRequiredService<AccountLockoutEventService>();
    }

    private static async Task<DateTimeOffset> SetLockoutAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        var user = await fixture.Db.Users
            .SingleAsync(item => item.Id == userId);

        user.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);

        await fixture.Db.SaveChangesAsync();

        return (await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == userId))
            .LockoutEnd!.Value;
    }

    [Fact]
    public async Task RecordAsync_CreatesLockoutEvent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-event");
        var lockoutEnd = await SetLockoutAsync(fixture, user.Id);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountLockoutEventService>();

        var recorded = await service.RecordAsync(
            user.Id,
            lockoutEnd,
            "NexaFlow-Test");

        Assert.True(recorded);

        var item = await fixture.Db.AccountSecurityEvents
            .SingleAsync(record =>
                record.UserId == user.Id &&
                record.Type == AccountSecurityEventType.AccountLocked);

        Assert.Equal(lockoutEnd, item.LockoutEnd);
        Assert.Equal("NexaFlow-Test", item.UserAgent);
    }

    [Fact]
    public async Task RecordAsync_DoesNotDuplicateSameLockout()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-repeat");
        var lockoutEnd = await SetLockoutAsync(fixture, user.Id);

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            Assert.True(await service.RecordAsync(
                user.Id, lockoutEnd, null));
        }

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            Assert.False(await service.RecordAsync(
                user.Id, lockoutEnd, null));
        }

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked));
    }

    [Fact]
    public async Task RecordAsync_AllowsNewLockoutPeriod()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-new-period");

        var firstEnd = await SetLockoutAsync(fixture, user.Id);

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            Assert.True(await service.RecordAsync(
                user.Id, firstEnd, null));
        }

        var secondEnd = firstEnd.AddMinutes(30);

        var account = await fixture.Db.Users
            .SingleAsync(item => item.Id == user.Id);

        account.LockoutEnd = secondEnd;
        await fixture.Db.SaveChangesAsync();

        secondEnd = (await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == user.Id))
            .LockoutEnd!.Value;

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            Assert.True(await service.RecordAsync(
                user.Id, secondEnd, null));
        }

        Assert.Equal(
            2,
            await fixture.Db.AccountSecurityEvents.CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked));
    }

    [Fact]
    public async Task RecordAsync_RejectsOutdatedLockoutPeriod()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-outdated");
        var currentEnd = await SetLockoutAsync(fixture, user.Id);

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountLockoutEventService>();

        Assert.False(await service.RecordAsync(
            user.Id,
            currentEnd.AddMinutes(-15),
            null));

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .Where(item => item.UserId == user.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task RecordAsync_RejectsUnknownAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountLockoutEventService>();

        Assert.False(await service.RecordAsync(
            "unknown-account-id",
            DateTimeOffset.UtcNow.AddMinutes(15),
            null));
    }

    [Fact]
    public async Task RecordAsync_ConcurrentCallsCreateOneEvent()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-concurrent");
        var lockoutEnd = await SetLockoutAsync(fixture, user.Id);

        async Task<bool> RecordAsync()
        {
            using var scope = fixture.CreateIndependentScope();

            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            return await service.RecordAsync(
                user.Id,
                lockoutEnd,
                null);
        }

        var results = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => RecordAsync()));

        Assert.Single(results, result => result);

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked));
    }

    [Fact]
    public async Task RecordAsync_PersistenceFailureCanBeRetried()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("lockout-failure");
        var lockoutEnd = await SetLockoutAsync(fixture, user.Id);

        fixture.SecurityEventFailure.FailNextWrite();

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RecordAsync(
                    user.Id, lockoutEnd, null));
        }

        Assert.Empty(await fixture.Db.AccountSecurityEvents
            .Where(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked)
            .ToListAsync());

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountLockoutEventService>();

            Assert.True(await service.RecordAsync(
                user.Id, lockoutEnd, null));
        }

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.AccountLocked));
    }
}
