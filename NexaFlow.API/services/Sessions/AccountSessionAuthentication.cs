using Microsoft.AspNetCore.Authentication;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionAuthentication
{
    public const string SessionIdKey = "nexaflow.session_id";

    public static readonly TimeSpan Lifetime =
        TimeSpan.FromHours(8);

    public static readonly TimeSpan PersistentLifetime =
        TimeSpan.FromDays(30);

    public static TimeSpan GetLifetime(bool isPersistent) =>
        isPersistent ? PersistentLifetime : Lifetime;

    public static bool TryGetSessionId(
        AuthenticationProperties? properties,
        out Guid sessionId)
    {
        sessionId = Guid.Empty;

        return properties is not null &&
            properties.Items.TryGetValue(
                SessionIdKey,
                out var value) &&
            Guid.TryParseExact(value, "D", out sessionId) &&
            sessionId != Guid.Empty;
    }
}
