using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Extensions;

public static class ExternalAuthenticationProviderExtensions
{
    public static IServiceCollection AddExternalAuthenticationProviders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddExternalAuthenticationCookie();

        var external = configuration
            .GetSection(ExternalAuthenticationOptions.SectionName)
            .Get<ExternalAuthenticationOptions>() ?? new();

        var authentication = services.AddAuthentication();

        if (external.Google.IsConfigured)
        {
            authentication.AddOpenIdConnect(
                ExternalAuthenticationSchemes.Google,
                _ => { });

            services.AddOptions<OpenIdConnectOptions>(
                    ExternalAuthenticationSchemes.Google)
                .Configure<IOptions<ExternalAuthenticationOptions>>(
                    (options, configured) =>
                        GoogleAuthenticationConfiguration.Configure(
                            options,
                            configured.Value.Google));
        }

        if (external.Microsoft.IsConfigured)
        {
            authentication.AddOpenIdConnect(
                ExternalAuthenticationSchemes.Microsoft,
                _ => { });

            services.AddOptions<OpenIdConnectOptions>(
                    ExternalAuthenticationSchemes.Microsoft)
                .Configure<IOptions<ExternalAuthenticationOptions>>(
                    (options, configured) =>
                        MicrosoftAuthenticationConfiguration.Configure(
                            options,
                            configured.Value.Microsoft));
        }

        return services;
    }

}
