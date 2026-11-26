using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountSecurityNotificationOptionsValidator(
    IOptions<EmailOptions> emailOptions)
    : IValidateOptions<AccountSecurityNotificationOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountSecurityNotificationOptions options)
    {
        var errors = new List<string>();

        if (options.PollingIntervalSeconds is < 1 or > 300)
        {
            errors.Add(
                "Notification polling interval must be " +
                "between 1 and 300 seconds.");
        }

        if (options.MaxAttempts is < 1 or > 10)
        {
            errors.Add(
                "Notification maximum attempts must be " +
                "between 1 and 10.");
        }

        if (options.InitialRetryDelaySeconds is < 5 or > 3600)
        {
            errors.Add(
                "Notification initial retry delay must be " +
                "between 5 and 3600 seconds.");
        }

        if (options.MaxRetryDelaySeconds is < 5 or > 86400)
        {
            errors.Add(
                "Notification maximum retry delay must be " +
                "between 5 and 86400 seconds.");
        }

        if (options.MaxRetryDelaySeconds <
            options.InitialRetryDelaySeconds)
        {
            errors.Add(
                "Notification maximum retry delay must not " +
                "be shorter than the initial retry delay.");
        }

        if (options.LeaseDurationSeconds is < 30 or > 1800)
        {
            errors.Add(
                "Notification lease duration must be " +
                "between 30 and 1800 seconds.");
        }

        if (options.BatchSize is < 1 or > 100)
        {
            errors.Add(
                "Notification batch size must be " +
                "between 1 and 100.");
        }

        if (options.DeliveredRetentionDays is < 1 or > 365)
        {
            errors.Add(
                "Delivered notification retention must be " +
                "between 1 and 365 days.");
        }

        if (options.FailedRetentionDays is < 1 or > 365)
        {
            errors.Add(
                "Failed notification retention must be " +
                "between 1 and 365 days.");
        }

        if (options.Enabled)
        {
            var email = emailOptions.Value;

            if (!email.Enabled)
            {
                errors.Add(
                    "Email delivery must be enabled before " +
                    "enabling account security notifications.");
            }

            if ((long)options.LeaseDurationSeconds <
                (long)email.TimeoutSeconds + 30)
            {
                errors.Add(
                    "Notification lease duration must exceed " +
                    "the email delivery timeout by at least " +
                    "30 seconds.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}