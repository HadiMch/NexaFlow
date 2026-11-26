using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountSecurityOptionsValidator
    : IValidateOptions<AccountSecurityOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountSecurityOptions options)
    {
        var errors = new List<string>();

        if (!IsValidFrontendUrl(options.FrontendBaseUrl))
        {
            errors.Add(
                "A valid HTTPS frontend base URL is required.");
        }

        if (options.EmailChangeExpirationMinutes is < 5 or > 60)
        {
            errors.Add(
                "Email change expiration must be between " +
                "5 and 60 minutes.");
        }

        if (options.PasswordResetExpirationMinutes is < 5 or > 30)
        {
            errors.Add(
                "Password reset expiration must be between " +
                "5 and 30 minutes.");
        }

        if (options.PasswordResetCooldownMinutes is < 1 or > 5)
        {
            errors.Add(
                "Password reset cooldown must be between " +
                "1 and 5 minutes.");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsValidFrontendUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > 2048 ||
            value.Any(char.IsControl) ||
            value.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (!Uri.TryCreate(
            value,
            UriKind.Absolute,
            out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttps &&
            !string.IsNullOrWhiteSpace(uri.Host) &&
            string.IsNullOrEmpty(uri.UserInfo) &&
            string.IsNullOrEmpty(uri.Query) &&
            string.IsNullOrEmpty(uri.Fragment) &&
            uri.AbsolutePath == "/";
    }
}