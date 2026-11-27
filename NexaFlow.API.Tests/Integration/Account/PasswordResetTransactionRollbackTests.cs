using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionRollbackTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedPasswordUpdate_RollsBackConsumption(
        bool unchangedPassword)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-rollback");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var password = unchangedPassword
            ? AuthenticationTestFixture.Password
            : "aaaaaaaaaaaaaaaa";

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token, password));

        Assert.Equal(
            unchangedPassword
                ? PasswordResetConfirmationStatus.PasswordUnchanged
                : PasswordResetConfirmationStatus.InvalidPassword,
            result.Status);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account,
            AuthenticationTestFixture.Password));

        var retry = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token));

        Assert.True(retry.Succeeded);
    }
}
