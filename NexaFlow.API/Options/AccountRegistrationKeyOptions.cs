namespace NexaFlow.API.Options;

public sealed class AccountRegistrationKeyOptions
{
    public const string SectionName =
        "AccountRegistrationKeys";

    public string KeyDirectory { get; set; } = string.Empty;

    public string CertificatePath { get; set; } = string.Empty;

    public string? CertificatePassword { get; set; }

    public AccountRegistrationHistoricalCertificateOptions[]
        HistoricalCertificates
    { get; set; } = [];
}
