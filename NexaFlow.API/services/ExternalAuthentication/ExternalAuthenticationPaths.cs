namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationPaths
{
    public const string GoogleCallback =
        "/api/auth/external/callback/google";

    public const string MicrosoftCallback =
        "/api/auth/external/callback/microsoft";

    public const string TemporaryCompletion =
        "/api/auth/external/complete";

    public const string Failure =
        "/login?externalAuthentication=failed";

    public const string NotLinked =
        "/login?externalAuthentication=not-linked";

    public const string MfaRequired =
        "/login?externalAuthentication=mfa-required";

    public const string LockedOut =
        "/login?externalAuthentication=locked";
}
