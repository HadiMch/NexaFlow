namespace NexaFlow.API.Options;

public sealed class WorkspaceInvitationOptions
{
    public const string SectionName = "WorkspaceInvitations";

    public int ExpirationHours { get; set; } = 24;

    public int ResendCooldownMinutes { get; set; } = 5;

    public int MaximumPendingPerWorkspace { get; set; } = 100;
}
