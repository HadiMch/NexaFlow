using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyChallengeTests
{
    [Fact]
    public void HashFromOptions_ReturnsSha256OfDecodedChallenge()
    {
        var challenge = RandomNumberGenerator.GetBytes(32);
        var json = JsonSerializer.Serialize(new
        {
            challenge = WebEncoders.Base64UrlEncode(challenge)
        });

        var expected = Convert.ToHexString(
            SHA256.HashData(challenge));

        Assert.Equal(
            expected,
            AccountPasskeyChallenge.HashFromOptions(json));
    }

    [Fact]
    public void HashFromOptions_IsDeterministic()
    {
        var challenge = RandomNumberGenerator.GetBytes(32);
        var json = JsonSerializer.Serialize(new
        {
            challenge = WebEncoders.Base64UrlEncode(challenge)
        });

        var first = AccountPasskeyChallenge.HashFromOptions(json);
        var second = AccountPasskeyChallenge.HashFromOptions(json);

        Assert.Equal(first, second);
    }

    [Fact]
    public void HashFromOptions_RejectsMissingChallenge()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions(
                """{"other":"value"}"""));
    }

    [Fact]
    public void HashFromOptions_RejectsNonObjectJson()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions("[]"));
    }

    [Fact]
    public void HashFromOptions_RejectsNonStringChallenge()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions(
                """{"challenge":123}"""));
    }

    [Fact]
    public void HashFromOptions_RejectsInvalidBase64Url()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions(
                """{"challenge":"%%%"}"""));
    }

    [Fact]
    public void HashFromOptions_RejectsMalformedJson()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions(
                """{"challenge":"""));
    }

    [Fact]
    public void HashFromOptions_RejectsEmptyChallenge()
    {
        Assert.Throws<InvalidOperationException>(
            () => AccountPasskeyChallenge.HashFromOptions(
                """{"challenge":""}"""));
    }

    [Fact]
    public void CreateUserHandle_ReturnsStable32ByteHandle()
    {
        const string userId = "passkey-test-user";

        var first = AccountPasskeyChallenge.CreateUserHandle(userId);
        var second = AccountPasskeyChallenge.CreateUserHandle(userId);

        Assert.Equal(32, first.Length);
        Assert.Equal(first, second);
    }

    [Fact]
    public void CreateUserHandle_SeparatesDifferentAccounts()
    {
        var first = AccountPasskeyChallenge.CreateUserHandle("account-one");
        var second = AccountPasskeyChallenge.CreateUserHandle("account-two");

        Assert.NotEqual(first, second);
    }
}
