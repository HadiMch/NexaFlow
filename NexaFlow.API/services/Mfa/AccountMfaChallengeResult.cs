namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaChallengeResult(
    string challengeToken,
    DateTime expiresAt)
{
    public string ChallengeToken { get; } = challengeToken;

    public DateTime ExpiresAt { get; } = expiresAt;

    public bool RequiresMfa => true;

    public override string ToString() =>
        nameof(AccountMfaChallengeResult);
}
