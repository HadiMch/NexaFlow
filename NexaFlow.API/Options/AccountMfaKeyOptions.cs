namespace NexaFlow.API.Options;

public sealed class AccountMfaKeyOptions
{
    public const string SectionName = "AccountMfaKeys";

    public string KeyDirectory { get; set; } = string.Empty;

    public string CertificatePath { get; set; } = string.Empty;

    public string? CertificatePassword { get; set; }

    public AccountRegistrationHistoricalCertificateOptions[]
        HistoricalCertificates
    { get; set; } = [];
}
