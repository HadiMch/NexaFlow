namespace NexaFlow.API.Services.Account;

public sealed record EmailChangeRequestResult(
    EmailChangeRequestStatus Status,
    DateTime? ExpiresAt = null)
{
    public bool Succeeded =>
        Status == EmailChangeRequestStatus.Success;
}