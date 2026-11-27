using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationTokenTests
{
    [Fact]
    public async Task ValidToken_IsAccepted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-valid");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        Assert.True(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("%%%")]
    [InlineData("YWJj=")]
    [InlineData("YWJj")]
    public async Task InvalidToken_IsRejected(string? token)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-invalid");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }

    [Fact]
    public async Task IncorrectHash_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-hash");

        var (request, token) =
            await CreateRequestAsync(fixture, user);

        request.TokenHash = new string('0', 64);

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, token));
    }

    [Fact]
    public async Task TokenForAnotherUser_IsRejectedEvenWithMatchingHash()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "reset-confirm-owner");

        var other = await fixture.CreateUserAsync(
            "reset-confirm-other");

        var (request, _) =
            await CreateRequestAsync(fixture, owner);

        var wrongToken = await fixture.Users
            .GeneratePasswordResetTokenAsync(other);

        request.TokenHash = new AccountVerificationTokenService()
            .HashToken(wrongToken);

        var encoded = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(wrongToken));

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(owner, request, encoded));
    }

    [Fact]
    public async Task DifferentTokenPurpose_IsRejectedEvenWithMatchingHash()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-purpose");

        var (request, _) =
            await CreateRequestAsync(fixture, user);

        var wrongToken = await fixture.Users.GenerateUserTokenAsync(
            user,
            fixture.Users.Options.Tokens.PasswordResetTokenProvider,
            "DifferentPurpose");

        request.TokenHash = new AccountVerificationTokenService()
            .HashToken(wrongToken);

        var encoded = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(wrongToken));

        Assert.False(await CreateValidator(fixture)
            .ValidateAsync(user, request, encoded));
    }
}
