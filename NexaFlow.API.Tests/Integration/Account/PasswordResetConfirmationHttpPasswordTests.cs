using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpPasswordTests
{
    [Theory]
    [InlineData("aaaaaaaaaaaaaaaa")]
    [InlineData(AuthenticationTestFixture.Password)]
    public async Task RejectedPassword_PreservesVerificationForRetry(
        string password)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-password-policy");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var rejected = await ConfirmHttpAsync(
            fixture, request.Id, token, password);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            rejected.StatusCode);

        var pending = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(pending.ConsumedAt);
        Assert.Null(pending.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        using var retry = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));
    }
}
