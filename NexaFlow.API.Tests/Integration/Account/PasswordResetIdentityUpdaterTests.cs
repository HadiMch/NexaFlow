using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetIdentityUpdaterTests
{
    private const string NewPassword =
        "NexaFlowRecoveredPassword!2026";

    [Fact]
    public async Task ValidReset_UpdatesPasswordAndSecurityStamp()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-success");

        var (_, token) =
            await CreateRequestAsync(fixture, user);

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;
        var originalEmail = user.Email;
        var originalUsername = user.UserName;

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var updater = new PasswordResetIdentityUpdater(
                fixture.Db,
                fixture.Users,
                new AccountVerificationTokenService());

            Assert.Equal(
                PasswordResetConfirmationStatus.Success,
                await updater.UpdateAsync(
                    user,
                    token,
                    NewPassword));

            await transaction.CommitAsync();
        }

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalHash, stored.PasswordHash);
        Assert.NotEqual(originalStamp, stored.SecurityStamp);

        Assert.Equal(originalEmail, stored.Email);
        Assert.Equal(originalUsername, stored.UserName);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            stored,
            NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            stored,
            AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task RolledBackReset_PreservesPasswordAndSecurityStamp()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-updater-rollback");

        var (_, token) =
            await CreateRequestAsync(fixture, user);

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        await using (var transaction =
            await fixture.Db.Database.BeginTransactionAsync())
        {
            var updater = new PasswordResetIdentityUpdater(
                fixture.Db,
                fixture.Users,
                new AccountVerificationTokenService());

            Assert.Equal(
                PasswordResetConfirmationStatus.Success,
                await updater.UpdateAsync(
                    user,
                    token,
                    NewPassword));

            await transaction.RollbackAsync();
        }

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, stored.PasswordHash);
        Assert.Equal(originalStamp, stored.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            stored,
            AuthenticationTestFixture.Password));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            stored,
            NewPassword));
    }
}
