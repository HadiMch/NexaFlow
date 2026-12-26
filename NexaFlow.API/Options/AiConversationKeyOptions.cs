namespace NexaFlow.API.Options;

public sealed class AiConversationKeyOptions
{
    public const string SectionName =
        "AiConversationKeys";

    public string KeyDirectory { get; set; } = string.Empty;

    public string CertificatePath { get; set; } = string.Empty;

    public string? CertificatePassword { get; set; }

    public AiConversationHistoricalCertificateOptions[]
        HistoricalCertificates
    { get; set; } = [];
}
