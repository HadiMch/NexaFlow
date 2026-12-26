using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using NexaFlow.API.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class MicrosoftAuthenticationConfigurationTests
{
    private static OpenIdConnectOptions CreateOptions()
    {
        var options = new OpenIdConnectOptions();

        MicrosoftAuthenticationConfiguration.Configure(
            options,
            new ExternalAuthenticationProviderOptions
            {
                Enabled = true,
                ClientId = "test-client",
                ClientSecret = "test-secret"
            });

        return options;
    }

    [Fact]
    public void Configure_UsesMicrosoftCommonAuthority()
    {
        var options = CreateOptions();

        Assert.Equal(
            MicrosoftAuthenticationConfiguration.Authority,
            options.Authority);
    }

    [Fact]
    public void Configure_UsesMicrosoftCallback()
    {
        var options = CreateOptions();

        Assert.Equal(
            ExternalAuthenticationPaths.MicrosoftCallback,
            options.CallbackPath);
    }

    [Fact]
    public void Configure_EnablesTenantAwareIssuerValidation()
    {
        var options = CreateOptions();

        Assert.True(
            options.TokenValidationParameters.ValidateIssuer);

        Assert.NotNull(
            options.TokenValidationParameters.IssuerValidator);
    }

    [Fact]
    public void Configure_UsesAuthorizationCodeAndPkce()
    {
        var options = CreateOptions();

        Assert.Equal("code", options.ResponseType);
        Assert.True(options.UsePkce);
        Assert.True(options.RequireHttpsMetadata);
    }

    [Fact]
    public void Configure_UsesIsolatedTemporaryCookie()
    {
        var options = CreateOptions();

        Assert.Equal(
            ExternalAuthenticationSchemes.TemporaryCookie,
            options.SignInScheme);

        Assert.False(options.SaveTokens);
    }
}
