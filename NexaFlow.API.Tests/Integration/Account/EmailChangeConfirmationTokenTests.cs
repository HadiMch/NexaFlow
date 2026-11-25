using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationTokenTests
{
    [Fact]
    public async Task ValidToken_IsAccepted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-valid");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            verification.EncodedToken);

        Assert.True(valid);
    }

    [Fact]
    public async Task TokenBelongingToAnotherAccount_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "confirmation-owner");

        var otherUser = await fixture.CreateUserAsync(
            "confirmation-other");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, owner);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            otherUser,
            verification.Request,
            verification.EncodedToken);

        Assert.False(valid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("%%%invalid%%%")]
    [InlineData("invalid=token")]
    [InlineData("a")]
    public async Task MalformedToken_IsRejected(
        string? encodedToken)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-malformed");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            encodedToken);

        Assert.False(valid);
    }

    [Fact]
    public async Task OversizedToken_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-oversized");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var oversizedToken = new string(
            'A',
            AccountVerificationTokenService
                .MaxEncodedTokenLength + 1);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            oversizedToken);

        Assert.False(valid);
    }

    [Fact]
    public async Task TamperedToken_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-tampered");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var tokenService =
            new AccountVerificationTokenService();

        Assert.True(
            tokenService.TryDecodeToken(
                verification.EncodedToken,
                out var originalToken));

        var tamperedToken =
            originalToken + "A";

        var encodedTamperedToken =
            WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(tamperedToken));

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            encodedTamperedToken);

        Assert.False(valid);
    }

    [Fact]
    public async Task IncorrectStoredTokenHash_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-wrong-hash");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var tokenService =
            new AccountVerificationTokenService();

        verification.Request.TokenHash =
            tokenService.HashToken("different-token");

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            verification.EncodedToken);

        Assert.False(valid);
    }

    [Fact]
    public async Task MatchingHash_WithInvalidIdentityToken_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-invalid-identity");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var invalidToken = "invalid-identity-token";

        var tokenService =
            new AccountVerificationTokenService();

        verification.Request.TokenHash =
            tokenService.HashToken(invalidToken);

        var encodedToken =
            WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(invalidToken));

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        var valid = await validator.ValidateAsync(
            user,
            verification.Request,
            encodedToken);

        Assert.False(valid);
    }
}