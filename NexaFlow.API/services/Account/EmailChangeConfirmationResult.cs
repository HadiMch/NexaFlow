namespace NexaFlow.API.Services.Account;

public sealed record EmailChangeConfirmationResult(
    EmailChangeConfirmationStatus Status)
{
    public bool Succeeded =>
        Status == EmailChangeConfirmationStatus.Success;
}