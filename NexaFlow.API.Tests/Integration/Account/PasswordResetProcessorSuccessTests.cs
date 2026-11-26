using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetProcessorTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetProcessorSuccessTests
{
    [Fact]
    public async Task EligibleAccount_ReceivesRecoveryEmail()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-success");

        var result = await ProcessAsync(fixture, user.Email!);

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            result);

        var message = Assert.Single(fixture.EmailSender.Messages);

        Assert.Equal(user.Email, message.ToAddress);

        Assert.Equal(
            "NexaFlow - Reset your password",
            message.Subject);

        var request = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(user.Email, request.OriginalEmail);
        Assert.Null(request.ConsumedAt);
        Assert.Null(request.CancelledAt);
        Assert.Equal(64, request.TokenHash.Length);

        Assert.Equal(
            TimeSpan.FromMinutes(15),
            request.ExpiresAt - request.CreatedAt);
    }

    [Fact]
    public async Task DeliveredToken_MatchesPersistedHash()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-token");

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            await ProcessAsync(fixture, user.Email!));

        var message = Assert.Single(fixture.EmailSender.Messages);

        var link = message.TextBody
            .Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://",
                StringComparison.Ordinal));

        var uri = new Uri(link);

        Assert.Empty(uri.Query);
        Assert.Equal("/account/reset-password", uri.AbsolutePath);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        var requestId = Guid.Parse(
            parameters["requestId"].ToString());

        var tokenService = new AccountVerificationTokenService();

        Assert.True(tokenService.TryDecodeToken(
            parameters["token"].ToString(),
            out var token));

        var request = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == requestId);

        Assert.Equal(user.Id, request.UserId);
        Assert.NotEqual(token, request.TokenHash);

        Assert.True(tokenService.MatchesHash(
            token!,
            request.TokenHash));

        Assert.True(await fixture.Users.VerifyUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token!));
    }

    [Fact]
    public async Task RecoveryRequest_DoesNotChangeAccountSecurity()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-processor-readonly");

        var passwordHash = user.PasswordHash;
        var securityStamp = user.SecurityStamp;
        var concurrencyStamp = user.ConcurrencyStamp;
        var failedAttempts = user.AccessFailedCount;

        Assert.Equal(
            PasswordResetProcessingResult.EmailSent,
            await ProcessAsync(fixture, user.Email!));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(passwordHash, stored.PasswordHash);
        Assert.Equal(securityStamp, stored.SecurityStamp);
        Assert.Equal(concurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(failedAttempts, stored.AccessFailedCount);
        Assert.Equal(user.Email, stored.Email);
        Assert.Equal(user.UserName, stored.UserName);
    }
}
