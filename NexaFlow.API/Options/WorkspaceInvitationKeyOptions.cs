namespace NexaFlow.API.Options;

public sealed class WorkspaceInvitationKeyOptions
{
    public const string SectionName =
        "WorkspaceInvitationKeys";

    public string KeyDirectory { get; set; } = string.Empty;

    public string CertificatePath { get; set; } = string.Empty;

    public string? CertificatePassword { get; set; }

    public WorkspaceInvitationHistoricalCertificateOptions[]
        HistoricalCertificates
    { get; set; } = [];
}
