using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpValidationTests
{
    [Theory]
    [InlineData("missing-id")]
    [InlineData("invalid-id")]
    [InlineData("oversized-id")]
    [InlineData("missing-token")]
    [InlineData("oversized-token")]
    [InlineData("short-password")]
    [InlineData("oversized-password")]
    [InlineData("mismatched-passwords")]
    public async Task InvalidInput_DoesNotConsumeVerification(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-input");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        string? requestId = request.Id.ToString("D");
        string? submittedToken = token;

        var password = NewPassword;
        var confirmation = NewPassword;

        switch (scenario)
        {
            case "missing-id":
                requestId = null;
                break;

            case "invalid-id":
                requestId = "invalid-guid";
                break;

            case "oversized-id":
                requestId = new string('a', 129);
                break;

            case "missing-token":
                submittedToken = null;
                break;

            case "oversized-token":
                submittedToken = new string('a', 4097);
                break;

            case "short-password":
                password = confirmation = "short";
                break;

            case "oversized-password":
                password = confirmation = new string('a', 257);
                break;

            case "mismatched-passwords":
                confirmation = "MismatchedPassword!2026";
                break;
        }

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            csrf,
            new
            {
                RequestId = requestId,
                Token = submittedToken,
                NewPassword = password,
                ConfirmNewPassword = confirmation
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
