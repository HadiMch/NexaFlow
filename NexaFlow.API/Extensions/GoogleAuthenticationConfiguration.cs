using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Extensions;

public static class GoogleAuthenticationConfiguration
{
    public const string Authority =
        "https://accounts.google.com";

    public static void Configure(
        OpenIdConnectOptions options,
        ExternalAuthenticationProviderOptions provider)
    {
        ExternalAuthenticationOidcConfiguration.Configure(
            options,
            provider,
            Authority,
            ExternalAuthenticationPaths.GoogleCallback);
    }
}
