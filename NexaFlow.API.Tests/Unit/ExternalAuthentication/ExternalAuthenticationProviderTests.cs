using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationProviderTests
{
    [Theory]
    [InlineData("Google")]
    [InlineData("Microsoft")]
    public void IsSupported_AcceptsKnownProviders(string provider)
    {
        Assert.True(
            ExternalAuthenticationProviders.IsSupported(provider));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("google")]
    [InlineData("microsoft")]
    [InlineData("Facebook")]
    [InlineData("GitHub")]
    [InlineData("Google ")]
    public void IsSupported_RejectsUnsupportedProviders(string? provider)
    {
        Assert.False(
            ExternalAuthenticationProviders.IsSupported(provider));
    }
}
