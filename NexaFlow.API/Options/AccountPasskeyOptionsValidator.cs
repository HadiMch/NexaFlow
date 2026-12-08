using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountPasskeyOptionsValidator
    : IValidateOptions<AccountPasskeyOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountPasskeyOptions options)
    {
        if (options.Enabled &&
            (string.IsNullOrWhiteSpace(options.ServerDomain) ||
             options.ServerDomain.Contains("://") ||
             options.ServerDomain.Contains('/')))
        {
            return ValidateOptionsResult.Fail(
                "AccountPasskeys:ServerDomain must be a hostname without a scheme or path.");
        }

        if (string.IsNullOrWhiteSpace(options.ServerName))
            return ValidateOptionsResult.Fail(
                "AccountPasskeys:ServerName is required.");

        if (options.Enabled &&
            (options.Origins.Length == 0 ||
             options.Origins.Any(origin =>
                 !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                 uri.Scheme != Uri.UriSchemeHttps)))
        {
            return ValidateOptionsResult.Fail(
                "Enabled passkeys require valid HTTPS origins.");
        }

        if (options.ChallengeLifetimeSeconds is < 60 or > 600)
            return ValidateOptionsResult.Fail(
                "ChallengeLifetimeSeconds must be between 60 and 600.");

        if (options.MaximumPasskeysPerAccount is < 1 or > 20)
            return ValidateOptionsResult.Fail(
                "MaximumPasskeysPerAccount must be between 1 and 20.");

        return ValidateOptionsResult.Success;
    }
}
