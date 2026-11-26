using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetEligibilityTests
{
    [Fact]
    public async Task ActiveConfirmedAccount_IsEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-eligible");

        var service = new PasswordResetEligibilityService(fixture.Users);

        var result = await service.FindEligibleAccountAsync(user.Email);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task EmailNormalization_ResolvesCorrectAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-normalized");

        var service = new PasswordResetEligibilityService(fixture.Users);

        var result = await service.FindEligibleAccountAsync(
            $"  {user.Email!.ToUpperInvariant()}  ");

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task UnknownAccount_IsNotEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(
            $"{Guid.NewGuid():N}@example.com"));
    }

    [Fact]
    public async Task InactiveAccount_IsNotEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-ineligible-inactive",
            isActive: false);

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(user.Email));
    }

    [Fact]
    public async Task UnconfirmedAccount_IsNotEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-ineligible-unconfirmed",
            emailConfirmed: false);

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(user.Email));
    }

    [Fact]
    public async Task LockedAccount_RemainsEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-eligible-locked");

        Assert.True((await fixture.Users.SetLockoutEndDateAsync(
            user,
            DateTimeOffset.UtcNow.AddMinutes(15))).Succeeded);

        var service = new PasswordResetEligibilityService(fixture.Users);

        var result = await service.FindEligibleAccountAsync(user.Email);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.True(await fixture.Users.IsLockedOutAsync(result));
    }

    [Fact]
    public async Task AccountWithoutPassword_IsNotEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-no-password");

        Assert.True(
            (await fixture.Users.RemovePasswordAsync(user)).Succeeded);

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(user.Email));
    }
}
