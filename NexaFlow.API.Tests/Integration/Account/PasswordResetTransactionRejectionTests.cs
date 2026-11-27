using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionRejectionTests
{
    [Theory]
    [InlineData("unknown-request")]
    [InlineData("invalid-request")]
    [InlineData("empty-request")]
    [InlineData("invalid-token")]
    [InlineData("empty-token")]
    [InlineData("oversized-token")]
    public async Task InvalidVerification_PreservesAccountAndRequest(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-transaction-invalid");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var requestId = request.Id.ToString("D");

        switch (scenario)
        {
            case "unknown-request":
                requestId = Guid.NewGuid().ToString("D");
                break;

            case "invalid-request":
                requestId = "invalid";
                break;

            case "empty-request":
                requestId = Guid.Empty.ToString("D");
                break;

            case "invalid-token":
                token = "YWJj";
                break;

            case "empty-token":
                token = "";
                break;

            case "oversized-token":
                token = new string('a', 4097);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        var result = await ConfirmAsync(
            fixture,
            new ConfirmPasswordResetDto
            {
                RequestId = requestId,
                Token = token,
                NewPassword = NewPassword,
                ConfirmNewPassword = NewPassword
            });

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            result.Status);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }
}
