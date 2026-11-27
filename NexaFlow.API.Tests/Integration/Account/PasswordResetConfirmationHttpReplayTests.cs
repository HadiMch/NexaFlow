using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpReplayTests
{
    [Fact]
    public async Task ConsumedVerification_CannotResetPasswordAgain()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-replay");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var confirmed = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var account = await fixture.ReloadUserAsync(user.Id);

        var passwordHash = account.PasswordHash;
        var securityStamp = account.SecurityStamp;

        var originalNotification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        using var replay = await ConfirmHttpAsync(
            fixture,
            request.Id,
            token,
            "AnotherRecoveryPassword!2026");

        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(passwordHash, account.PasswordHash);
        Assert.Equal(securityStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(originalNotification.Id, notification.Id);
        Assert.Equal(request.Id, notification.EventId);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
