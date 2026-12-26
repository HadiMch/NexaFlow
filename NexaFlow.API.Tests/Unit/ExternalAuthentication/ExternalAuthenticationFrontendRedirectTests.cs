using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;
using Xunit;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationFrontendRedirectTests
{
    private static ExternalAuthenticationFrontendRedirect CreateRedirect()
    {
        return new ExternalAuthenticationFrontendRedirect(
            Microsoft.Extensions.Options.Options.Create(new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173/"
            }));
    }

    [Theory]
    [InlineData(
        "/login?externalAuthentication=failed",
        "https://localhost:5173/login?externalAuthentication=failed")]
    [InlineData(
        "/login?externalAuthentication=not-linked",
        "https://localhost:5173/login?externalAuthentication=not-linked")]
    [InlineData(
        "/login?externalAuthentication=mfa-required",
        "https://localhost:5173/login?externalAuthentication=mfa-required")]
    [InlineData(
        "/dashboard",
        "https://localhost:5173/dashboard")]
    public void Build_UsesConfiguredFrontendOrigin(
        string path,
        string expected)
    {
        var redirect = CreateRedirect();

        Assert.Equal(expected, redirect.Build(path));
    }

    [Theory]
    [InlineData("//attacker.example/login")]
    [InlineData("https://attacker.example/login")]
    [InlineData("/\\attacker.example/login")]
    [InlineData("")]
    public void Build_RejectsUnsafeRedirectPaths(string path)
    {
        var redirect = CreateRedirect();

        Assert.Throws<ArgumentException>(
            () => redirect.Build(path));
    }
}