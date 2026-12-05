using Microsoft.Extensions.Options;

namespace NexaFlow.API.Options;

public sealed class AccountRegistrationKeyOptionsValidator
    : IValidateOptions<AccountRegistrationKeyOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AccountRegistrationKeyOptions options)
    {
        var errors = new List<string>();

        var historical = options.HistoricalCertificates;

        if (historical is null || historical.Length > 10)
        {
            return ValidateOptionsResult.Fail(
                "Invalid historical registration certificate configuration.");
        }

        var configured =
            !string.IsNullOrWhiteSpace(options.KeyDirectory) ||
            !string.IsNullOrWhiteSpace(options.CertificatePath) ||
            !string.IsNullOrEmpty(options.CertificatePassword) ||
            historical.Length > 0;

        if (!configured)
        {
            return ValidateOptionsResult.Success;
        }

        if (!IsAbsolutePath(options.KeyDirectory))
        {
            errors.Add(
                "Registration key directory must be an absolute path.");
        }

        if (!IsAbsolutePath(options.CertificatePath))
        {
            errors.Add(
                "Registration certificate must use an absolute path.");
        }

        if (string.IsNullOrEmpty(options.CertificatePassword))
        {
            errors.Add(
                "Registration certificate password is required.");
        }

        foreach (var certificate in historical)
        {
            if (certificate is null ||
                !IsAbsolutePath(certificate.CertificatePath) ||
                string.IsNullOrEmpty(certificate.CertificatePassword))
            {
                errors.Add(
                    "Invalid historical registration certificate.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsAbsolutePath(string? path)
    {
        return !string.IsNullOrWhiteSpace(path) &&
            !path.Any(char.IsControl) &&
            Path.IsPathFullyQualified(path);
    }
}
