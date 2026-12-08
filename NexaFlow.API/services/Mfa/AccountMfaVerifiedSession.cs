using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaVerifiedSession(
    ApplicationUser account,
    AccountSession session)
{
    public ApplicationUser Account { get; } = account;

    public AccountSession Session { get; } = session;

    public override string ToString() =>
        nameof(AccountMfaVerifiedSession);
}
