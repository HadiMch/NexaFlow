using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationAccountTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("email-changed")]
    [InlineData("password-removed")]
    [InlineData("missing-stamp")]
    [InlineData("wrong-owner")]
    public async Task InvalidAccountState_IsRejected(string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-account");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        switch (scenario)
        {
            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            case "email-changed":
                user.Email = $"{Guid.NewGuid():N}@example.com";
                break;

            case "password-removed":
                user.PasswordHash = null;
                break;

            case "missing-stamp":
                user.SecurityStamp = null;
                break;

            case "wrong-owner":
                request.UserId = Guid.NewGuid().ToString();
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));

        fixture.Db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task SecurityStampRotation_InvalidatesRecoveryToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-revoked");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        var result = await fixture.Users
            .UpdateSecurityStampAsync(user);

        Assert.True(result.Succeeded);

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }

    [Fact]
    public async Task PasswordChange_InvalidatesRecoveryToken()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-password-change");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        var result = await fixture.Users.ChangePasswordAsync(
            user,
            AuthenticationTestFixture.Password,
            "NexaFlowChangedPassword!2026");

        Assert.True(result.Succeeded);

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }
}
