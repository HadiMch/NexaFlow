using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationOidcConfigurationTests
{
    private static OpenIdConnectOptions CreateOptions()
    {
        var options = new OpenIdConnectOptions();

        GoogleAuthenticationConfiguration.Configure(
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
    public void Configure_UsesAuthorizationCodeWithPkce()
    {
        var options = CreateOptions();

        Assert.Equal("code", options.ResponseType);
        Assert.True(options.UsePkce);
        Assert.True(options.RequireHttpsMetadata);
    }

    [Fact]
    public void Configure_UsesIsolatedTemporaryAuthentication()
    {
        var options = CreateOptions();

        Assert.Equal(
            ExternalAuthenticationSchemes.TemporaryCookie,
            options.SignInScheme);

        Assert.NotEqual(
            "Identity.Application",
            options.SignInScheme);

        Assert.False(options.SaveTokens);
        Assert.False(options.GetClaimsFromUserInfoEndpoint);
    }

    [Fact]
    public void Configure_EnforcesTokenValidation()
    {
        var validation = CreateOptions().TokenValidationParameters;

        Assert.True(validation.ValidateIssuer);
        Assert.True(validation.ValidateAudience);
        Assert.True(validation.ValidateLifetime);
        Assert.True(validation.ValidateIssuerSigningKey);
        Assert.True(validation.RequireSignedTokens);
        Assert.True(validation.RequireExpirationTime);
        Assert.Equal("test-client", validation.ValidAudience);
    }

    [Fact]
    public void Configure_EnforcesNonceValidation()
    {
        var options = CreateOptions();

        Assert.True(options.ProtocolValidator.RequireNonce);

        Assert.Equal(
            ExternalAuthenticationSecurity.ChallengeLifetime,
            options.ProtocolValidator.NonceLifetime);
    }

    [Fact]
    public void Configure_UsesSecureCorrelationAndNonceCookies()
    {
        var options = CreateOptions();

        Assert.True(options.CorrelationCookie.HttpOnly);
        Assert.True(options.NonceCookie.HttpOnly);

        Assert.Equal(
            CookieSecurePolicy.Always,
            options.CorrelationCookie.SecurePolicy);

        Assert.Equal(
            CookieSecurePolicy.Always,
            options.NonceCookie.SecurePolicy);

        Assert.Equal(
            SameSiteMode.None,
            options.CorrelationCookie.SameSite);

        Assert.Equal(
            SameSiteMode.None,
            options.NonceCookie.SameSite);
    }

    [Fact]
    public void Configure_RequestsOnlyIdentityScopes()
    {
        var options = CreateOptions();

        Assert.Equal(
            new[] { "email", "openid", "profile" },
            options.Scope.OrderBy(x => x).ToArray());

        Assert.DoesNotContain("offline_access", options.Scope);
    }

    [Fact]
    public void Configure_UsesDedicatedGoogleAuthorityAndCallback()
    {
        var options = CreateOptions();

        Assert.Equal(
            "https://accounts.google.com",
            options.Authority);

        Assert.Equal(
            ExternalAuthenticationPaths.GoogleCallback,
            options.CallbackPath.Value);
    }
}
