namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceInvitationRevocationResult
{
    Revoked = 0,
    InvalidRequest = 1,
    Forbidden = 2,
    Unavailable = 3,
    Conflict = 4
}
