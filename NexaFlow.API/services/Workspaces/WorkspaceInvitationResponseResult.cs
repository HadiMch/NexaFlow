namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceInvitationResponseResult
{
    Accepted = 0,
    Declined = 1,
    InvalidInvitation = 2,
    AlreadyMember = 3,
    Conflict = 4
}
