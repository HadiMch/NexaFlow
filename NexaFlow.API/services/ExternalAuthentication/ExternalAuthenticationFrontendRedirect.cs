using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationFrontendRedirect(
    IOptions<AccountSecurityOptions> securityOptions)
{
    private readonly Uri frontendBaseUri =
        new(securityOptions.Value.FrontendBaseUrl, UriKind.Absolute);

    public string Build(string path)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            path[0] != '/' ||
            path.StartsWith("//", StringComparison.Ordinal) ||
            path.Contains('\\') ||
            path.Any(char.IsControl))
        {
            throw new ArgumentException(
                "The frontend redirect path is invalid.",
                nameof(path));
        }

        var destination = new Uri(frontendBaseUri, path);

        if (!string.Equals(
                destination.Scheme,
                frontendBaseUri.Scheme,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                destination.Authority,
                frontendBaseUri.Authority,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "The frontend redirect must remain on the configured origin.",
                nameof(path));
        }

        return destination.AbsoluteUri;
    }
}