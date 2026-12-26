using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationTokenTests
{
    private readonly ExternalAuthenticationTokenService service = new();

    [Fact]
    public void Generate_ReturnsCanonicalToken()
    {
        var token = service.Generate();

        Assert.Equal(43, token.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
    }

    [Fact]
    public void Generate_ProducesDistinctTokens()
    {
        var tokens = Enumerable.Range(0, 1000)
            .Select(_ => service.Generate())
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(1000, tokens.Count);
    }

    [Fact]
    public void TryHash_ReturnsStableHash()
    {
        var token = service.Generate();

        Assert.True(service.TryHash(token, out var first));
        Assert.True(service.TryHash(token, out var second));

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
        Assert.NotEqual(token, first);
    }

    [Fact]
    public void TryHash_DistinguishesDifferentTokens()
    {
        Assert.True(service.TryHash(service.Generate(), out var first));
        Assert.True(service.TryHash(service.Generate(), out var second));

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("===========================================")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    public void TryHash_RejectsInvalidTokens(string? token)
    {
        Assert.False(service.TryHash(token, out var hash));
        Assert.Empty(hash);
    }

    [Fact]
    public void TryHash_RejectsPaddedToken()
    {
        var token = service.Generate() + "=";

        Assert.False(service.TryHash(token, out _));
    }
}
