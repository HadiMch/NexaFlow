using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionAuthenticatedContext
{
    private static readonly object SessionKey = new();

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

        if (context.Items.TryGetValue(
                SessionKey,
                out var existing) &&
            !Equals(existing, sessionId))
        {
            throw new InvalidOperationException(
                "The authenticated session cannot be changed.");
        }

        context.Items[SessionKey] = sessionId;
    }

    public static bool TryGetSessionId(
        HttpContext context,
        out Guid sessionId)
    {
        sessionId = Guid.Empty;

        if (!context.Items.TryGetValue(
                SessionKey,
                out var value) ||
            value is not Guid selected ||
            selected == Guid.Empty)
        {
            return false;
        }

        sessionId = selected;

        return true;
    }
}
