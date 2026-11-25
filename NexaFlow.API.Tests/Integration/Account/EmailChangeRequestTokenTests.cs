using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestTokenTests
{
    [Fact]
    public async Task DeliveredToken_IsValidIdentityToken()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-token-valid");

        var newEmail = CreateEmail();

        await CreateRequestAsync(
            fixture,
            user,
            newEmail);

        var verification = ReadVerification(fixture);

        var valid = await fixture.Users.VerifyUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.ChangeEmailTokenProvider,
            $"ChangeEmail:{newEmail}",
            verification.Token);

        Assert.True(valid);
    }

    [Fact]
    public async Task DeliveredToken_MatchesStoredHash()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-token-hash");

        await CreateRequestAsync(
            fixture,
            user,
            CreateEmail());

        var verification = ReadVerification(fixture);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(request =>
                request.UserId == user.Id);

        var tokenService =
            new AccountVerificationTokenService();

        Assert.Equal(
            pending.Id,
            verification.RequestId);

        Assert.True(
            tokenService.MatchesHash(
                verification.Token,
                pending.TokenHash));

        Assert.NotEqual(
            verification.Token,
            pending.TokenHash);

        Assert.Equal(64, pending.TokenHash.Length);
    }

    [Fact]
    public async Task DeliveredToken_IsBoundToRequestedEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-token-purpose");

        await CreateRequestAsync(
            fixture,
            user,
            CreateEmail());

        var verification = ReadVerification(fixture);

        var differentEmail = CreateEmail();

        var valid = await fixture.Users.VerifyUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.ChangeEmailTokenProvider,
            $"ChangeEmail:{differentEmail}",
            verification.Token);

        Assert.False(valid);
    }

    [Fact]
    public async Task DeliveredToken_CannotBeUsedByAnotherAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var firstUser =
            await fixture.CreateUserAsync("email-token-owner");

        var secondUser =
            await fixture.CreateUserAsync("email-token-other");

        var newEmail = CreateEmail();

        await CreateRequestAsync(
            fixture,
            firstUser,
            newEmail);

        var verification = ReadVerification(fixture);

        var valid = await fixture.Users.VerifyUserTokenAsync(
            secondUser,
            fixture.Users.Options.Tokens.ChangeEmailTokenProvider,
            $"ChangeEmail:{newEmail}",
            verification.Token);

        Assert.False(valid);
    }

    private static async Task CreateRequestAsync(
        AuthenticationTestFixture fixture,
        NexaFlow.API.Models.ApplicationUser user,
        string newEmail)
    {
        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                new RequestEmailChangeDto
                {
                    NewEmail = newEmail,
                    CurrentPassword =
                        AuthenticationTestFixture.Password
                });

        Assert.True(result.Succeeded);
    }

    private static (Guid RequestId, string Token)
        ReadVerification(AuthenticationTestFixture fixture)
    {
        var message = Assert.Single(
            fixture.EmailSender.Messages);

        var link = message.TextBody
            .Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://",
                StringComparison.Ordinal));

        var uri = new Uri(link);

        Assert.Empty(uri.Query);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        var requestId = Guid.Parse(
            parameters["requestId"].ToString());

        var tokenService =
            new AccountVerificationTokenService();

        Assert.True(
            tokenService.TryDecodeToken(
                parameters["token"].ToString(),
                out var token));

        return (requestId, token);
    }

    private static string CreateEmail()
    {
        return $"replacement-{Guid.NewGuid():N}@example.com";
    }
}