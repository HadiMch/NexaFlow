using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountRegistrationOptionsValidator
    : IValidateOptions<AccountRegistrationOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountRegistrationOptions options)
    {
        var failures = new List<string>();

        if (options.VerificationExpirationMinutes is < 10 or > 1440)
        {
            failures.Add(
                "Registration verification expiration must be between 10 and 1440 minutes.");
        }

        if (options.ResendCooldownMinutes is < 1 or > 60)
        {
            failures.Add(
                "Registration resend cooldown must be between 1 and 60 minutes.");
        }

        if (options.ResendCooldownMinutes >=
            options.VerificationExpirationMinutes)
        {
            failures.Add(
                "Registration resend cooldown must be shorter than verification expiration.");
        }

        if (options.UnverifiedAccountRetentionHours is < 24 or > 720)
        {
            failures.Add(
                "Unverified account retention must be between 24 and 720 hours.");
        }

        if ((long)options.UnverifiedAccountRetentionHours * 60 <=
            options.VerificationExpirationMinutes)
        {
            failures.Add(
                "Unverified account retention must exceed verification expiration.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
