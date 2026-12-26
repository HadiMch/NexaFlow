using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Validators;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Extensions;

public static class MicrosoftAuthenticationConfiguration
{
    public const string Authority =
        "https://login.microsoftonline.com/common/v2.0";

    public static void Configure(
        OpenIdConnectOptions options,
        ExternalAuthenticationProviderOptions provider)
    {
        ExternalAuthenticationOidcConfiguration.Configure(
            options,
            provider,
            Authority,
            ExternalAuthenticationPaths.MicrosoftCallback);

        var issuerValidator =
            AadIssuerValidator.GetAadIssuerValidator(Authority);

        options.TokenValidationParameters.IssuerValidator =
            issuerValidator.Validate;
    }
}
