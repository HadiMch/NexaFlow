using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class ExternalAuthenticationOptionsValidator
    : IValidateOptions<ExternalAuthenticationOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        ExternalAuthenticationOptions options)
    {
        var failures = new List<string>();

        ValidateProvider("Google", options.Google, failures);

        ValidateProvider("Microsoft", options.Microsoft, failures);

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void ValidateProvider(
        string provider,
        ExternalAuthenticationProviderOptions? options,
        ICollection<string> failures)
    {
        if (options is null)
        {
            failures.Add(
                $"{provider} authentication configuration is required.");

            return;
        }

        if (!options.Enabled)
            return;

        if (!IsValidCredential(options.ClientId))
        {
            failures.Add(
                $"{provider} authentication requires a valid client identifier.");
        }

        if (!IsValidCredential(options.ClientSecret))
        {
            failures.Add(
                $"{provider} authentication requires a valid client secret.");
        }
    }

    private static bool IsValidCredential(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               value.Length <= 4096 &&
               string.Equals(value, value.Trim(), StringComparison.Ordinal) &&
               !value.Any(char.IsControl);
    }
}
