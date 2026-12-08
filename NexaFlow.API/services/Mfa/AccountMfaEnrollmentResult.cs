namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaEnrollmentResult(
    string key,
    string enrollmentUri,
    DateTime expiresAt)
{
    public string Key { get; } = key;

    public string EnrollmentUri { get; } = enrollmentUri;

    public DateTime ExpiresAt { get; } = expiresAt;

    public override string ToString() =>
        nameof(AccountMfaEnrollmentResult);
}
