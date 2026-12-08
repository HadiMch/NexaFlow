namespace NexaFlow.API.Services.Mfa;

public static class AccountMfaSecurity
{
    public const string Issuer = "NexaFlow";

    public const int AuthenticatorKeyBytes = 20;

    public const int AuthenticatorCodeLength = 6;

    public const int AuthenticatorPeriodSeconds = 30;

    public const int RecoveryCodeCount = 10;

    public const int RecoveryCodeBytes = 16;

    public const int ChallengeTokenBytes = 32;

    public const int MaximumChallengeAttempts = 5;

    public static readonly TimeSpan ChallengeLifetime =
        TimeSpan.FromMinutes(5);

    public static readonly TimeSpan EnrollmentLifetime =
        TimeSpan.FromMinutes(10);
}
