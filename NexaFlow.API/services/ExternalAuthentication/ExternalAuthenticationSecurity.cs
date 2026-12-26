namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationSecurity
{
    public static readonly TimeSpan ChallengeLifetime =
        TimeSpan.FromMinutes(5);

    public static readonly TimeSpan CompletionLifetime =
        TimeSpan.FromMinutes(2);

    public const int MaximumProviderSubjectLength = 255;

    public const int MaximumIssuerLength = 512;

    public const int MaximumReturnPathLength = 2048;

    public const int TokenBytes = 32;
}
