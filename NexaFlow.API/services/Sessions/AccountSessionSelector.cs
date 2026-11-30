namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionSelector
{
    public const string HeaderName = "X-Account-Session";

    public const string CookiePrefix =
        "__Host-NexaFlow.Auth.";

    public static bool TryParse(
        string? value,
        out Guid sessionId)
    {
        sessionId = Guid.Empty;

        return value is not null &&
            value.Length == 32 &&
            Guid.TryParseExact(value, "N", out sessionId) &&
            sessionId != Guid.Empty &&
            string.Equals(
                value,
                sessionId.ToString("N"),
                StringComparison.Ordinal);
    }

    public static string GetCookieName(Guid sessionId)
    {
        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid session identifier is required.",
                nameof(sessionId));
        }

        return CookiePrefix + sessionId.ToString("N");
    }
}
