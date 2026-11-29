using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountFailedSignInEventTests
{
    [Fact]
    public async Task Record_PersistsFailedSignInEvent()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-sign-in");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        Assert.True(await service.RecordAsync(
            user.Id, "Test Browser"));

        var item = await fixture.Db.AccountSecurityEvents
            .AsNoTracking()
            .SingleAsync(record => record.UserId == user.Id);

        Assert.Equal(
            AccountSecurityEventType.SignInFailed,
            item.Type);

        Assert.Equal("Test Browser", item.UserAgent);
        Assert.Null(item.SessionId);
    }

    [Fact]
    public async Task Record_SuppressesRepeatedFailures()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-throttle");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        Assert.True(await service.RecordAsync(user.Id, null));

        for (var index = 0; index < 5; index++)
        {
            Assert.False(await service.RecordAsync(user.Id, null));
        }

        Assert.Equal(1, await fixture.Db.AccountSecurityEvents
            .CountAsync(record => record.UserId == user.Id));
    }

    [Fact]
    public async Task Record_RejectsUnknownAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        var userId = Guid.NewGuid().ToString();

        Assert.False(await service.RecordAsync(userId, null));

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(record => record.UserId == userId));
    }

    [Fact]
    public async Task Record_ThrottleIsIsolatedByAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var first = await fixture.CreateUserAsync("failed-first");
        var second = await fixture.CreateUserAsync("failed-second");

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        Assert.True(await service.RecordAsync(first.Id, null));
        Assert.True(await service.RecordAsync(second.Id, null));

        Assert.False(await service.RecordAsync(first.Id, null));
        Assert.False(await service.RecordAsync(second.Id, null));
    }

    [Fact]
    public async Task Record_AllowsFailureAfterThrottleInterval()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("failed-interval");

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        var db = scope.ServiceProvider
            .GetRequiredService<NexaFlow.API.Data.AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<AccountFailedSignInEventService>();

        var item = writer.Add(
            user.Id,
            AccountSecurityEventType.SignInFailed);

        item.OccurredAt = DateTime.UtcNow.AddMinutes(-6);

        await db.SaveChangesAsync();

        Assert.True(await service.RecordAsync(user.Id, null));

        Assert.Equal(2, await fixture.Db.AccountSecurityEvents
            .CountAsync(record => record.UserId == user.Id));
    }
}
