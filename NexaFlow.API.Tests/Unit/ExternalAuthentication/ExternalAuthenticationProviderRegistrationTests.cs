using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationProviderRegistrationTests
{
    private static ServiceProvider CreateProvider(
        bool googleEnabled = true,
        bool microsoftEnabled = true,
        bool googleCredentialsConfigured = true,
        bool microsoftCredentialsConfigured = true)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ExternalAuthentication:Google:Enabled"] =
                googleEnabled.ToString(),
            ["ExternalAuthentication:Google:ClientId"] =
                googleEnabled && googleCredentialsConfigured ? "google-client" : "",
            ["ExternalAuthentication:Google:ClientSecret"] =
                googleEnabled && googleCredentialsConfigured ? "google-secret" : "",

            ["ExternalAuthentication:Microsoft:Enabled"] =
                microsoftEnabled.ToString(),
            ["ExternalAuthentication:Microsoft:ClientId"] =
                microsoftEnabled && microsoftCredentialsConfigured ? "microsoft-client" : "",
            ["ExternalAuthentication:Microsoft:ClientSecret"] =
                microsoftEnabled && microsoftCredentialsConfigured ? "microsoft-secret" : ""
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddDataProtection();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "test.default";
            options.DefaultChallengeScheme = "test.challenge";
        });

        services.AddExternalAuthenticationModule(configuration);

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Module_RegistersAllThreeIsolatedSchemes()
    {
        using var provider = CreateProvider();

        var schemes = provider.GetRequiredService<
            IAuthenticationSchemeProvider>();

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.TemporaryCookie));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Google));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Microsoft));
    }

    [Fact]
    public void Module_ConfiguresGoogleOidcOptions()
    {
        using var provider = CreateProvider();

        var options = provider.GetRequiredService<
            IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(ExternalAuthenticationSchemes.Google);

        Assert.Equal("google-client", options.ClientId);
        Assert.Equal(
            GoogleAuthenticationConfiguration.Authority,
            options.Authority);

        Assert.Equal(
            ExternalAuthenticationPaths.GoogleCallback,
            options.CallbackPath);

        Assert.Equal(
            ExternalAuthenticationSchemes.TemporaryCookie,
            options.SignInScheme);
    }

    [Fact]
    public void Module_ConfiguresMicrosoftOidcOptions()
    {
        using var provider = CreateProvider();

        var options = provider.GetRequiredService<
            IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(ExternalAuthenticationSchemes.Microsoft);

        Assert.Equal("microsoft-client", options.ClientId);

        Assert.Equal(
            MicrosoftAuthenticationConfiguration.Authority,
            options.Authority);

        Assert.Equal(
            ExternalAuthenticationPaths.MicrosoftCallback,
            options.CallbackPath);

        Assert.NotNull(
            options.TokenValidationParameters.IssuerValidator);
    }

    [Theory]
    [InlineData(false, true, "Google", false)]
    [InlineData(true, false, "Microsoft", false)]
    [InlineData(true, true, "Google", true)]
    [InlineData(true, true, "Microsoft", true)]
    public void Module_RespectsProviderAvailability(
        bool googleEnabled,
        bool microsoftEnabled,
        string providerName,
        bool expected)
    {
        using var provider = CreateProvider(
            googleEnabled,
            microsoftEnabled);

        var availability = provider.GetRequiredService<
            ExternalAuthenticationProviderAvailability>();

        Assert.Equal(
            expected,
            availability.IsEnabled(providerName));
    }

    [Fact]
    public void Module_PreservesExistingAuthenticationDefaults()
    {
        using var provider = CreateProvider();

        var options = provider.GetRequiredService<
            IOptions<AuthenticationOptions>>().Value;

        Assert.Equal("test.default", options.DefaultAuthenticateScheme);
        Assert.Equal("test.challenge", options.DefaultChallengeScheme);
    }

    [Fact]
    public async Task Module_RegistersOnlyMicrosoftWhenGoogleDisabled()
    {
        using var provider = CreateProvider(googleEnabled: false);
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        Assert.Null(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Google));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Microsoft));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.TemporaryCookie));
    }

    [Fact]
    public async Task Module_RegistersOnlyGoogleWhenMicrosoftDisabled()
    {
        using var provider = CreateProvider(microsoftEnabled: false);
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Google));

        Assert.Null(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Microsoft));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.TemporaryCookie));
    }

    [Fact]
    public async Task Module_DoesNotRegisterGoogleWithIncompleteCredentials()
    {
        using var provider = CreateProvider(
            googleCredentialsConfigured: false);

        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        Assert.Null(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Google));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Microsoft));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.TemporaryCookie));
    }

    [Fact]
    public async Task Module_DoesNotRegisterMicrosoftWithIncompleteCredentials()
    {
        using var provider = CreateProvider(
            microsoftCredentialsConfigured: false);

        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Google));

        Assert.Null(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.Microsoft));

        Assert.NotNull(await schemes.GetSchemeAsync(
            ExternalAuthenticationSchemes.TemporaryCookie));
    }
}
