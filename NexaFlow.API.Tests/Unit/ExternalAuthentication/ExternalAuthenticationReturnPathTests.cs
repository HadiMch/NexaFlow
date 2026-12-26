using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationReturnPathTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/register")]
    [InlineData("/dashboard")]
    [InlineData("/account")]
    [InlineData("/security")]
    [InlineData("/workspaces")]
    public void IsAllowed_AcceptsKnownLocalDestinations(string path)
    {
        Assert.True(
            ExternalAuthenticationReturnPath.IsAllowed(path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("https://example.com")]
    [InlineData("http://example.com")]
    [InlineData("//example.com")]
    [InlineData("/\\example.com")]
    [InlineData("\\example.com")]
    [InlineData("/%2fexample.com")]
    [InlineData("/%5cexample.com")]
    [InlineData("/login?returnUrl=https://example.com")]
    [InlineData("/login#external")]
    [InlineData("/../login")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/LOGIN")]
    [InlineData("/SECURITY")]
    [InlineData("/security?returnUrl=https://example.com")]
    [InlineData("/security#external")]
    [InlineData("/security/")]
    public void IsAllowed_RejectsUnapprovedDestinations(string? path)
    {
        Assert.False(
            ExternalAuthenticationReturnPath.IsAllowed(path));
    }
}
