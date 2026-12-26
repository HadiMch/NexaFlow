using Microsoft.Extensions.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Options;

public sealed class EmailOptionsValidator
    : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        EmailOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var errors = new List<string>();

        if (string.Equals(
            options.Transport,
            EmailOptions.SmtpTransport,
            StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(options.Host) ||
                options.Host.Length > 255 ||
                options.Host.Any(char.IsControl) ||
                Uri.CheckHostName(options.Host) == UriHostNameType.Unknown)
            {
                errors.Add("A valid SMTP host is required.");
            }

            if (options.Port is not (465 or 587))
            {
                errors.Add("SMTP port must be 465 or 587.");
            }

            if (string.IsNullOrWhiteSpace(options.Username) ||
                options.Username.Length > 255 ||
                options.Username.Any(char.IsControl))
            {
                errors.Add("A valid SMTP username is required.");
            }

            if (string.IsNullOrWhiteSpace(options.Password))
            {
                errors.Add("SMTP password is required.");
            }
        }
        else if (string.Equals(
            options.Transport,
            EmailOptions.GmailApiTransport,
            StringComparison.OrdinalIgnoreCase))
        {
            var credentials = new[]
            {
                options.GmailClientId,
                options.GmailClientSecret,
                options.GmailRefreshToken
            };

            if (credentials.Any(value =>
                string.IsNullOrWhiteSpace(value) ||
                value.Length > 4096 ||
                value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))))
            {
                errors.Add("Valid Gmail OAuth credentials are required.");
            }
        }
        else
        {
            errors.Add("Unsupported email transport.");
        }

        if (!EmailAddressValidator.IsValid(options.FromAddress))
        {
            errors.Add("A valid sender email address is required.");
        }

        if (string.IsNullOrWhiteSpace(options.FromName) ||
            options.FromName.Length > 100 ||
            options.FromName.Any(char.IsControl))
        {
            errors.Add("A valid sender name is required.");
        }

        if (options.TimeoutSeconds is < 5 or > 120)
        {
            errors.Add("Email timeout must be between 5 and 120 seconds.");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
