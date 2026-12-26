using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationTokenTests
{
    private readonly AccountRegistrationTokenService tokens =
        new(new AccountVerificationTokenService());

    [Fact]
    public void GeneratedToken_IsValid()
    {
        var token = tokens.GenerateToken();

        Assert.Equal(43, token.Length);
        Assert.True(tokens.IsValidToken(token));
    }

    [Fact]
    public void GeneratedTokens_AreDistinct()
    {
        var generated = Enumerable.Range(0, 1000)
            .Select(_ => tokens.GenerateToken())
            .ToArray();

        Assert.Equal(1000, generated.Distinct().Count());
    }

    [Fact]
    public void TokenHash_IsDeterministic()
    {
        var token = tokens.GenerateToken();

        var hash = tokens.HashToken(token);

        Assert.Matches("^[0-9A-F]{64}$", hash);
        Assert.Equal(hash, tokens.HashToken(token));
        Assert.NotEqual(token, hash);
    }

    [Fact]
    public void CorrectToken_MatchesHash()
    {
        var token = tokens.GenerateToken();

        Assert.True(tokens.MatchesToken(
            token, tokens.HashToken(token)));
    }

    [Fact]
    public void DifferentToken_DoesNotMatch()
    {
        var token = tokens.GenerateToken();
        var other = tokens.GenerateToken();

        Assert.False(tokens.MatchesToken(
            other, tokens.HashToken(token)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("abc+/=")]
    public void InvalidToken_IsRejected(string? token)
    {
        Assert.False(tokens.IsValidToken(token));
        Assert.False(tokens.MatchesToken(token, new string('A', 64)));
    }

    [Fact]
    public void NonCanonicalToken_IsRejected()
    {
        var token = new string('A', 42) + "B";

        Assert.False(tokens.IsValidToken(token));
    }

    [Fact]
    public void OversizedToken_IsRejected()
    {
        Assert.False(tokens.IsValidToken(new string('A', 4096)));
    }

    [Fact]
    public void InvalidToken_CannotBeHashed()
    {
        Assert.Throws<ArgumentException>(
            () => tokens.HashToken("invalid"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    public void InvalidHash_IsRejected(string? hash)
    {
        Assert.False(tokens.MatchesToken(
            tokens.GenerateToken(), hash));
    }
}
