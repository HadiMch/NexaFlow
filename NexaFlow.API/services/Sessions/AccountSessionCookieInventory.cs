using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieInventory
{
    public static IReadOnlyCollection<Guid> GetSessionIds(
        IRequestCookieCollection cookies)
    {
        var sessions = new HashSet<Guid>();

        foreach (var cookie in cookies)
        {
            if (!cookie.Key.StartsWith(
                    AccountSessionSelector.CookiePrefix,
                    StringComparison.Ordinal))
            {
                continue;
            }

            var suffix = cookie.Key[
                AccountSessionSelector.CookiePrefix.Length..];

            if (suffix.Length < 32 ||
                !AccountSessionSelector.TryParse(
                    suffix[..32],
                    out var sessionId))
            {
                continue;
            }

            var remainder = suffix[32..];

            if (remainder.Length == 0 ||
                IsRecognizedChunk(remainder))
            {
                sessions.Add(sessionId);
            }
        }

        return sessions.ToArray();
    }

    private static bool IsRecognizedChunk(string suffix)
    {
        return suffix.Length == 2 &&
            suffix[0] == 'C' &&
            suffix[1] >= '1' &&
            suffix[1] <= '0' +
                AccountSessionCookieBounds.MaximumChunks;
    }
}
