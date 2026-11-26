using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationLeaseTests
{
    [Fact]
    public async Task ValidLease_IsOwned()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        var service = CreateService(test);

        Assert.True(await service.IsOwnedAsync(
            item.Id, item.LeaseId!.Value));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IncorrectIdentifier_IsRejected(
        bool incorrectNotification)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        Assert.False(await CreateService(test).IsOwnedAsync(
            incorrectNotification ? Guid.NewGuid() : item.Id,
            incorrectNotification ? item.LeaseId!.Value : Guid.NewGuid()));
    }

    [Fact]
    public async Task ExpiredLease_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: true);

        Assert.False(await CreateService(test).IsOwnedAsync(
            item.Id, item.LeaseId!.Value));
    }

    [Fact]
    public async Task ExactExpiration_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        var service = new AccountSecurityNotificationLeaseService(
            test.Fixture.Db,
            new FixedClock(new DateTimeOffset(
                item.LeaseExpiresAt!.Value)));

        Assert.False(await service.IsOwnedAsync(
            item.Id, item.LeaseId!.Value));
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Pending)]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task NonProcessingNotification_IsRejected(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(status);

        Assert.False(await CreateService(test).IsOwnedAsync(
            item.Id, Guid.NewGuid()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmptyIdentifier_IsRejected(bool emptyNotification)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await CreateService(test).IsOwnedAsync(
                emptyNotification ? Guid.Empty : Guid.NewGuid(),
                emptyNotification ? Guid.NewGuid() : Guid.Empty));
    }

    [Fact]
    public async Task LeaseService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationLeaseService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationLeaseService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationLeaseService>());
    }

    private static AccountSecurityNotificationLeaseService
        CreateService(AccountSecurityNotificationClaimTestHelper test)
    {
        return new(
            test.Fixture.Db,
            new FixedClock(new DateTimeOffset(
                AccountSecurityNotificationClaimTestHelper.Now)));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
