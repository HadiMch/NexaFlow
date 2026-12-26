namespace NexaFlow.API.Services.Workspaces;

public enum WorkspaceInvitationDeliveryProcessingResult
{
    NoDelivery = 0,
    Delivered = 1,
    DeliveryFailed = 2,
    LeaseLost = 3,
    InvitationIneligible = 4,
    InvalidProtectedToken = 5,
    InvalidMessage = 6
}
