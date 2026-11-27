using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetLockoutRecoveryTests
{
    [Fact]
    public async Task SuccessfulReset_ClearsTemporaryLockout()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-lockout-success");

        Assert.True((await fixture.Users
            .SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddMinutes(15)))
            .Succeeded);

        Assert.True(await fixture.Users.IsLockedOutAsync(user));

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token));

        Assert.True(result.Succeeded);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.False(await fixture.Users.IsLockedOutAsync(stored));
        Assert.Null(stored.LockoutEnd);
        Assert.Equal(0, stored.AccessFailedCount);
        Assert.True(stored.LockoutEnabled);
        Assert.True(stored.IsActive);
        Assert.True(stored.EmailConfirmed);
    }

    [Fact]
    public async Task SuccessfulReset_ClearsFailedLoginAttempts()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-failed-attempts");

        Assert.True((await fixture.Users
            .AccessFailedAsync(user)).Succeeded);

        Assert.True((await fixture.Users
            .AccessFailedAsync(user)).Succeeded);

        Assert.Equal(2, user.AccessFailedCount);

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token))).Succeeded);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(0, stored.AccessFailedCount);
        Assert.True(stored.LockoutEnabled);
    }

    [Fact]
    public async Task FailedReset_PreservesLockout()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-lockout-failure");

        Assert.True((await fixture.Users
            .SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddMinutes(15)))
            .Succeeded);

        user = await fixture.ReloadUserAsync(user.Id);

        var originalLockout = user.LockoutEnd;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(
                request.Id,
                token,
                AuthenticationTestFixture.Password));

        Assert.False(result.Succeeded);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalLockout, stored.LockoutEnd);
        Assert.True(await fixture.Users.IsLockedOutAsync(stored));
    }
}
