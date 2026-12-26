namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceInvitationDeliveryPreparationResult
{
    Ready = 0,
    LeaseUnavailable = 1,
    InvitationIneligible = 2,
    InvalidProtectedToken = 3,
    InvalidMessage = 4
}
