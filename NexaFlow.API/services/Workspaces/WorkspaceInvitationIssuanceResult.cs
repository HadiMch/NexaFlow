namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceInvitationIssuanceResult
{
    Created = 0,
    InvalidRequest = 1,
    Forbidden = 2,
    Suppressed = 3,
    Conflict = 4
}
