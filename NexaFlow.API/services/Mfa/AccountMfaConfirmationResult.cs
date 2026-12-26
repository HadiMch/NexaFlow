namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaConfirmationResult(
    IReadOnlyList<string> recoveryCodes)
{
    public IReadOnlyList<string> RecoveryCodes { get; } =
        recoveryCodes;

    public override string ToString() =>
        nameof(AccountMfaConfirmationResult);
}
