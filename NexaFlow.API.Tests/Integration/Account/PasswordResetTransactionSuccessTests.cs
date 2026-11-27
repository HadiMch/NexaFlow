using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionSuccessTests
{
    [Fact]
    public async Task ValidConfirmation_ConsumesRequestAndChangesPassword()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-success");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token));

        Assert.True(result.Succeeded);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.NotEqual(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalHash, account.PasswordHash);
        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));
    }

    [Fact]
    public async Task SuccessfulReset_PreservesAccountIdentity()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-identity");

        var email = user.Email;
        var username = user.UserName;
        var normalizedEmail = user.NormalizedEmail;
        var normalizedUsername = user.NormalizedUserName;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token))).Succeeded);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(email, stored.Email);
        Assert.Equal(username, stored.UserName);
        Assert.Equal(normalizedEmail, stored.NormalizedEmail);
        Assert.Equal(normalizedUsername, stored.NormalizedUserName);
        Assert.True(stored.IsActive);
        Assert.True(stored.EmailConfirmed);
    }

    [Fact]
    public async Task ReplayedConfirmation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-replay");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var dto = CreateDto(request.Id, token);

        Assert.True((await ConfirmAsync(fixture, dto)).Succeeded);

        var account = await fixture.ReloadUserAsync(user.Id);

        var hash = account.PasswordHash;
        var stamp = account.SecurityStamp;

        var replay = await ConfirmAsync(
            fixture,
            CreateDto(
                request.Id,
                token,
                "DifferentRecoveryPassword!2026"));

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            replay.Status);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(hash, account.PasswordHash);
        Assert.Equal(stamp, account.SecurityStamp);
    }
}
