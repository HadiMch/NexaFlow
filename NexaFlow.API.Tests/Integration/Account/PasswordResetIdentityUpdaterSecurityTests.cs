using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetIdentityUpdaterSecurityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("aaaaaaaaaaaaaaaa")]
    public async Task InvalidPassword_IsRejected(
        string? password)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-invalid-password");

        var (_, token) =
            await CreateRequestAsync(fixture, user);

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var updater = new PasswordResetIdentityUpdater(
            fixture.Db,
            fixture.Users,
            new AccountVerificationTokenService());

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidPassword,
            await updater.UpdateAsync(user, token, password));

        Assert.Equal(originalHash, user.PasswordHash);
        Assert.Equal(originalStamp, user.SecurityStamp);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ExistingPassword_IsRejectedWithoutModification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-unchanged");

        var (_, token) =
            await CreateRequestAsync(fixture, user);

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var updater = new PasswordResetIdentityUpdater(
            fixture.Db,
            fixture.Users,
            new AccountVerificationTokenService());

        Assert.Equal(
            PasswordResetConfirmationStatus.PasswordUnchanged,
            await updater.UpdateAsync(
                user,
                token,
                AuthenticationTestFixture.Password));

        Assert.Equal(originalHash, user.PasswordHash);
        Assert.Equal(originalStamp, user.SecurityStamp);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task InvalidToken_DoesNotModifyPassword()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-invalid-token");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var updater = new PasswordResetIdentityUpdater(
            fixture.Db,
            fixture.Users,
            new AccountVerificationTokenService());

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            await updater.UpdateAsync(
                user,
                "YWJj",
                "NexaFlowRecoveredPassword!2026"));

        Assert.Equal(originalHash, user.PasswordHash);
        Assert.Equal(originalStamp, user.SecurityStamp);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task MissingTransaction_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-no-transaction");

        var (_, token) =
            await CreateRequestAsync(fixture, user);

        var updater = new PasswordResetIdentityUpdater(
            fixture.Db,
            fixture.Users,
            new AccountVerificationTokenService());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => updater.UpdateAsync(
                user,
                token,
                "NexaFlowRecoveredPassword!2026"));
    }
}
