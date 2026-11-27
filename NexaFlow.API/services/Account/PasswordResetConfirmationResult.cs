namespace NexaFlow.API.Services.Account;

public sealed record PasswordResetConfirmationResult(
    PasswordResetConfirmationStatus Status)
{
    public bool Succeeded =>
        Status == PasswordResetConfirmationStatus.Success;
}
