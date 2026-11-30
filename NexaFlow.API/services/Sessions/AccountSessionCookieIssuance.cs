using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieIssuance
{
    private static readonly object SessionKey = new();
    private static readonly object ExpirationKey = new();

    public static void SetSessionId(
        HttpContext context,
        Guid sessionId)
    {
        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid session identifier is required.",
                nameof(sessionId));
        }

        if (context.Items.ContainsKey(SessionKey))
        {
            throw new InvalidOperationException(
                "A session has already been selected for issuance.");
        }

        context.Items[SessionKey] = sessionId;
    }

    public static bool TryGetSessionId(
        HttpContext context,
        out Guid sessionId)
    {
        sessionId = Guid.Empty;

        if (!context.Items.TryGetValue(SessionKey, out var value) ||
            value is not Guid selected ||
            selected == Guid.Empty)
        {
            return false;
        }

        sessionId = selected;

        return true;
    }

    public static void SetExpiration(
        HttpContext context,
        DateTimeOffset expiresUtc)
    {
        if (!TryGetSessionId(context, out _))
        {
            throw new InvalidOperationException(
                "A session must be selected before setting expiration.");
        }

        if (context.Items.ContainsKey(ExpirationKey))
        {
            throw new InvalidOperationException(
                "Session expiration has already been assigned.");
        }

        context.Items[ExpirationKey] =
            expiresUtc.ToUniversalTime();
    }

    public static bool TryGetExpiration(
        HttpContext context,
        out DateTimeOffset expiresUtc)
    {
        expiresUtc = default;

        if (!context.Items.TryGetValue(
                ExpirationKey,
                out var value) ||
            value is not DateTimeOffset expiration)
        {
            return false;
        }

        expiresUtc = expiration;

        return true;
    }
}
