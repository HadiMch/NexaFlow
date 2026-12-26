using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class DataProtectionKeyOptionsValidator
    : IValidateOptions<DataProtectionKeyOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        DataProtectionKeyOptions options)
    {
        var errors = new List<string>();

        if (options.HistoricalCertificates is null ||
            options.HistoricalCertificates.Length > 10)
        {
            return ValidateOptionsResult.Fail(
                "Invalid historical Data Protection certificate configuration.");
        }

        if (!IsAbsolutePath(options.KeyDirectory))
            errors.Add("Data Protection key directory must be absolute.");

        if (!IsAbsolutePath(options.CertificatePath))
            errors.Add("Data Protection certificate path must be absolute.");

        if (string.IsNullOrEmpty(options.CertificatePassword))
            errors.Add("Data Protection certificate password is required.");

        foreach (var historical in options.HistoricalCertificates)
        {
            if (historical is null ||
                !IsAbsolutePath(historical.CertificatePath) ||
                string.IsNullOrEmpty(historical.CertificatePassword))
            {
                errors.Add("Invalid historical Data Protection certificate.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsAbsolutePath(string? path) =>
        !string.IsNullOrWhiteSpace(path) &&
        !path.Any(char.IsControl) &&
        Path.IsPathFullyQualified(path);
}