namespace NexaFlow.API.Options;

public sealed class AiConversationHistoricalCertificateOptions
{
    public string CertificatePath { get; set; } = string.Empty;

    public string? CertificatePassword { get; set; }
}
