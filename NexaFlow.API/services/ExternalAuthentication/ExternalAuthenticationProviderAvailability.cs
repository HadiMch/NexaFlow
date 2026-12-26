using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationProviderAvailability(
    IOptions<ExternalAuthenticationOptions> options)
{
    public bool IsEnabled(string? provider)
    {
        return provider switch
        {
            ExternalAuthenticationProviders.Google =>
                options.Value.Google.IsConfigured,

            ExternalAuthenticationProviders.Microsoft =>
                options.Value.Microsoft.IsConfigured,

            _ => false
        };
    }
}
