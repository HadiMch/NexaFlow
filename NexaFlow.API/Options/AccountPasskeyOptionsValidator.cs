using System.Globalization;
using System.Net;
using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountPasskeyOptionsValidator
    : IValidateOptions<AccountPasskeyOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountPasskeyOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ServerName))
            return ValidateOptionsResult.Fail(
                "AccountPasskeys:ServerName is required.");

        if (options.ChallengeLifetimeSeconds is < 60 or > 600)
            return ValidateOptionsResult.Fail(
                "ChallengeLifetimeSeconds must be between 60 and 600.");

        if (options.MaximumPasskeysPerAccount is < 1 or > 20)
            return ValidateOptionsResult.Fail(
                "MaximumPasskeysPerAccount must be between 1 and 20.");

        if (!options.Enabled)
            return ValidateOptionsResult.Success;

        if (!TryNormalizeRpId(options.ServerDomain, out var rpId))
            return ValidateOptionsResult.Fail(
                "AccountPasskeys:ServerDomain must be a valid DNS hostname.");

        if (options.Origins is not { Length: > 0 })
            return ValidateOptionsResult.Fail(
                "Enabled passkeys require valid HTTPS origins.");

        foreach (var origin in options.Origins)
        {
            if (!IsAllowedOrigin(origin, rpId))
            {
                return ValidateOptionsResult.Fail(
                    "Every passkey origin must use HTTPS and belong to the configured RP ID.");
            }
        }

        return ValidateOptionsResult.Success;
    }

    private static bool TryNormalizeRpId(
        string? value,
        out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(value) ||
            value != value.Trim() ||
            value.Contains("://") ||
            value.Contains('/') ||
            value.Contains(':') ||
            value.EndsWith('.') ||
            value.Any(char.IsControl) ||
            value.Any(char.IsWhiteSpace))
        {
            return false;
        }

        try
        {
            normalized = new IdnMapping()
                .GetAscii(value)
                .ToLowerInvariant();

            return Uri.CheckHostName(normalized) ==
                       UriHostNameType.Dns &&
                   !IPAddress.TryParse(normalized, out _);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IsAllowedOrigin(
        string? origin,
        string rpId)
    {
        if (!Uri.TryCreate(
                origin,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            uri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            return false;
        }

        var host = uri.IdnHost;

        if (Uri.CheckHostName(host) != UriHostNameType.Dns ||
            host.EndsWith('.'))
        {
            return false;
        }

        return host.Equals(
                   rpId,
                   StringComparison.OrdinalIgnoreCase) ||
               host.EndsWith(
                   "." + rpId,
                   StringComparison.OrdinalIgnoreCase);
    }
}
