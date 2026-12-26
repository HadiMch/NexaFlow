namespace NexaFlow.API.Options;

public sealed class DataProtectionKeyOptions
{
    public const string SectionName = "DataProtection";

    public string KeyDirectory { get; set; } = string.Empty;
    public string CertificatePath { get; set; } = string.Empty;
    public string? CertificatePassword { get; set; }

    public DataProtectionHistoricalCertificateOptions[] HistoricalCertificates
        { get; set; } = [];
}