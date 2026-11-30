using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionRequestSelector
{
    public static bool TryGetSessionId(
        HttpContext context,
        out Guid sessionId)
    {
        sessionId = Guid.Empty;

        if (!context.Request.Headers.TryGetValue(
                AccountSessionSelector.HeaderName,
                out var values) ||
            values.Count != 1)
        {
            return false;
        }

        if (!AccountSessionSelector.TryParse(
                values[0],
                out var parsed))
        {
            return false;
        }

        sessionId = parsed;

        return true;
    }
}
