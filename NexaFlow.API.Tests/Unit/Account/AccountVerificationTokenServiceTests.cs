using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountVerificationTokenServiceTests
{
    private readonly AccountVerificationTokenService service =
        new();

    [Fact]
    public void HashToken_ReturnsSha256HexadecimalHash()
    {
        var hash = service.HashToken("abc");

        Assert.Equal(
            "BA7816BF8F01CFEA414140DE5DAE2223" +
            "B00361A396177A9CB410FF61F20015AD",
            hash);

        Assert.Equal(64, hash.Length);
    }

    [Fact]
    public void SameToken_ProducesSameHash()
    {
        Assert.Equal(
            service.HashToken("verification-token"),
            service.HashToken("verification-token"));
    }

    [Fact]
    public void DifferentTokens_ProduceDifferentHashes()
    {
        Assert.NotEqual(
            service.HashToken("first-token"),
            service.HashToken("second-token"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MissingToken_CannotBeHashed(string? token)
    {
        Assert.Throws<ArgumentException>(
            () => service.HashToken(token!));
    }

    [Fact]
    public void MatchingToken_IsAccepted()
    {
        const string token = "verification-token";

        var hash = service.HashToken(token);

        Assert.True(service.MatchesHash(token, hash));
    }

    [Fact]
    public void ModifiedToken_IsRejected()
    {
        var hash = service.HashToken("original-token");

        Assert.False(
            service.MatchesHash("modified-token", hash));
    }

    [Fact]
    public void TokenComparison_IsCaseSensitive()
    {
        var hash = service.HashToken("VerificationToken");

        Assert.False(
            service.MatchesHash("verificationtoken", hash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-hash")]
    public void InvalidStoredHash_IsRejected(string? hash)
    {
        Assert.False(
            service.MatchesHash("verification-token", hash));
    }

    [Fact]
    public void NonHexadecimalHash_IsRejected()
    {
        Assert.False(
            service.MatchesHash(
                "verification-token",
                new string('Z', 64)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MissingToken_DoesNotMatchHash(string? token)
    {
        var hash = service.HashToken("verification-token");

        Assert.False(service.MatchesHash(token, hash));
    }

    [Theory]
    [InlineData("verification-token")]
    [InlineData("abc+/==")]
    [InlineData("token&value=123")]
    [InlineData("verification-رمز")]
    public void ValidEncodedToken_IsDecoded(string original)
    {
        var encoded = Encode(original);

        Assert.True(
            service.TryDecodeToken(encoded, out var decoded));

        Assert.Equal(original, decoded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("abc+")]
    [InlineData("abc/")]
    [InlineData("abc=")]
    [InlineData("abc def")]
    [InlineData("abc%20")]
    [InlineData("a")]
    public void InvalidEncodedToken_IsRejected(string? encoded)
    {
        Assert.False(
            service.TryDecodeToken(encoded, out var decoded));

        Assert.Empty(decoded);
    }

    [Fact]
    public void InvalidUtf8_IsRejected()
    {
        var encoded = WebEncoders.Base64UrlEncode(
            new byte[] { 0xFF, 0xFE });

        Assert.False(
            service.TryDecodeToken(encoded, out _));
    }

    [Theory]
    [InlineData("token\r\n")]
    [InlineData("token\0")]
    [InlineData("token\t")]
    public void DecodedControlCharacters_AreRejected(
        string original)
    {
        Assert.False(
            service.TryDecodeToken(Encode(original), out _));
    }

    [Fact]
    public void OversizedEncodedToken_IsRejected()
    {
        var encoded = new string('a', 4097);

        Assert.False(
            service.TryDecodeToken(encoded, out _));
    }

    [Fact]
    public void MaximumEncodedLength_IsAccepted()
    {
        var original = new string('a', 3072);

        var encoded = Encode(original);

        Assert.Equal(4096, encoded.Length);

        Assert.True(
            service.TryDecodeToken(encoded, out var decoded));

        Assert.Equal(original, decoded);
    }

    [Fact]
    public void NonCanonicalBase64Url_IsRejected()
    {
        Assert.False(
            service.TryDecodeToken("YR", out _));
    }

    private static string Encode(string token)
    {
        return WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));
    }
}