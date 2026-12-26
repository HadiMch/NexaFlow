using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationSchemeTests
{
    [Theory]
    [InlineData("Google", "NexaFlow.External.Google")]
    [InlineData("Microsoft", "NexaFlow.External.Microsoft")]
    public void ResolveProviderScheme_ReturnsDedicatedScheme(
        string provider,
        string expected)
    {
        Assert.Equal(
            expected,
            ExternalAuthenticationSchemes.ResolveProviderScheme(provider));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("google")]
    [InlineData("Identity.Application")]
    [InlineData("NexaFlow.ExternalAuthentication")]
    [InlineData("Unknown")]
    public void ResolveProviderScheme_RejectsUnsupportedSchemes(
        string? provider)
    {
        Assert.Null(
            ExternalAuthenticationSchemes.ResolveProviderScheme(provider));
    }

    [Fact]
    public void ExternalSchemes_AreIndependent()
    {
        var schemes = new[]
        {
            ExternalAuthenticationSchemes.Google,
            ExternalAuthenticationSchemes.Microsoft,
            ExternalAuthenticationSchemes.TemporaryCookie
        };

        Assert.Equal(3, schemes.Distinct().Count());

        Assert.DoesNotContain("Identity.Application", schemes);
    }
}
