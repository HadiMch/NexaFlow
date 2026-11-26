using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTokenTests
{
    [Fact]
    public async Task GeneratedToken_IsValidForPasswordReset()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-token");
        var service = new PasswordResetTokenService(fixture.Users);

        var token = await service.GenerateAsync(user);

        Assert.False(string.IsNullOrWhiteSpace(token));

        Assert.True(await fixture.Users.VerifyUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token));
    }

    [Fact]
    public async Task GeneratedToken_CannotBeUsedForAnotherAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = await fixture.CreateUserAsync("reset-token-first");
        var second = await fixture.CreateUserAsync("reset-token-second");

        var service = new PasswordResetTokenService(fixture.Users);
        var token = await service.GenerateAsync(first);

        Assert.False(await fixture.Users.VerifyUserTokenAsync(
            second,
            fixture.Users.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token));
    }

    [Fact]
    public async Task SecurityStampRotation_InvalidatesGeneratedToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-token-stamp");
        var service = new PasswordResetTokenService(fixture.Users);

        var token = await service.GenerateAsync(user);

        Assert.True(
            (await fixture.Users.UpdateSecurityStampAsync(user)).Succeeded);

        Assert.False(await fixture.Users.VerifyUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token));
    }

    [Fact]
    public async Task InactiveAccount_CannotGenerateToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-token-inactive",
            isActive: false);

        var service = new PasswordResetTokenService(fixture.Users);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GenerateAsync(user));
    }

    [Fact]
    public async Task UnconfirmedAccount_CannotGenerateToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-token-unconfirmed",
            emailConfirmed: false);

        var service = new PasswordResetTokenService(fixture.Users);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GenerateAsync(user));
    }
}
