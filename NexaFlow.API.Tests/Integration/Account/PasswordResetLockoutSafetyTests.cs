using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetLockoutSafetyTests
{
    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "lockout-no-transaction");

        var service = new PasswordResetLockoutRecoveryService(
            fixture.Db,
            fixture.Users);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ClearAsync(user));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task IneligibleAccount_IsRejected(
        bool active,
        bool confirmed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "lockout-ineligible",
            emailConfirmed: confirmed,
            isActive: active);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service = new PasswordResetLockoutRecoveryService(
            fixture.Db,
            fixture.Users);

        var result = await service.ClearAsync(user);

        Assert.False(result.Succeeded);
        Assert.Equal(active, user.IsActive);
        Assert.Equal(confirmed, user.EmailConfirmed);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task RolledBackRecovery_PreservesFailedAttempts()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "lockout-rollback");

        Assert.True((await fixture.Users
            .AccessFailedAsync(user)).Succeeded);

        Assert.True((await fixture.Users
            .AccessFailedAsync(user)).Succeeded);

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var service =
                new PasswordResetLockoutRecoveryService(
                    fixture.Db,
                    fixture.Users);

            Assert.True((await service.ClearAsync(user)).Succeeded);

            Assert.Equal(0, user.AccessFailedCount);

            await transaction.RollbackAsync();
        }

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(2, stored.AccessFailedCount);
        Assert.True(stored.LockoutEnabled);
    }
}
