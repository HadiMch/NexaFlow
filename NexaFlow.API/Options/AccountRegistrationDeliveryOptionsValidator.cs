using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountRegistrationDeliveryOptionsValidator(
    IOptions<EmailOptions> emailOptions)
    : IValidateOptions<AccountRegistrationDeliveryOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountRegistrationDeliveryOptions options)
    {
        var errors = new List<string>();

        if (options.PollingIntervalSeconds is < 1 or > 300)
        {
            errors.Add("Invalid registration polling interval.");
        }

        if (options.MaxAttempts is < 1 or > 10)
        {
            errors.Add("Invalid registration maximum attempts.");
        }

        if (options.InitialRetryDelaySeconds is < 5 or > 3600)
        {
            errors.Add("Invalid registration initial retry delay.");
        }

        if (options.MaxRetryDelaySeconds is < 5 or > 86400)
        {
            errors.Add("Invalid registration maximum retry delay.");
        }

        if (options.MaxRetryDelaySeconds <
            options.InitialRetryDelaySeconds)
        {
            errors.Add("Maximum retry delay is below initial delay.");
        }

        if (options.LeaseDurationSeconds is < 60 or > 1800)
        {
            errors.Add("Invalid registration lease duration.");
        }

        if (options.BatchSize is < 1 or > 100)
        {
            errors.Add("Invalid registration delivery batch size.");
        }

        if (options.TerminalRetentionDays is < 1 or > 365)
        {
            errors.Add("Invalid registration delivery retention.");
        }

        if (options.Enabled)
        {
            var email = emailOptions.Value;

            if (!email.Enabled)
            {
                errors.Add(
                    "Email must be enabled for registration delivery.");
            }

            if ((long)options.LeaseDurationSeconds <
                (long)email.TimeoutSeconds + 30)
            {
                errors.Add(
                    "Registration lease must exceed email timeout " +
                    "by at least 30 seconds.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
