using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpRejectionTests
{
    [Theory]
    [InlineData("invalid-token")]
    [InlineData("wrong-id")]
    [InlineData("expired")]
    [InlineData("cancelled")]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("security-stamp")]
    public async Task InvalidVerification_DoesNotModifyAccount(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-rejection");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var requestId = request.Id;

        switch (scenario)
        {
            case "invalid-token":
                token = "invalid-verification-token";
                break;

            case "wrong-id":
                requestId = Guid.NewGuid();
                break;

            case "expired":
                request.CreatedAt = DateTime.UtcNow.AddHours(-2);
                request.ExpiresAt = DateTime.UtcNow.AddHours(-1);
                break;

            case "cancelled":
                request.CancelledAt = request.CreatedAt.AddSeconds(1);
                break;

            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            case "security-stamp":
                Assert.True((await fixture.Users
                    .UpdateSecurityStampAsync(user)).Succeeded);
                break;
        }

        await fixture.Db.SaveChangesAsync();

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;
        var originalConcurrencyStamp = request.ConcurrencyStamp;

        using var response = await ConfirmHttpAsync(
            fixture, requestId, token);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "The verification is invalid or expired.",
            body);

        Assert.DoesNotContain(user.Email!, body);
        Assert.DoesNotContain(token, body);
        Assert.DoesNotContain(NewPassword, body);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);

        Assert.Equal(
            originalConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
