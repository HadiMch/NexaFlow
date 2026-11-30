using System.Text;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieBudget
{
    public const int MaximumSessions = 5;
    public const int MaximumAuthenticationCookieBytes = 12000;

    public static bool CanIssue(
        IRequestCookieCollection cookies,
        int additionalCookieBytes)
    {
        if (additionalCookieBytes <= 0 ||
            additionalCookieBytes > MaximumAuthenticationCookieBytes)
        {
            return false;
        }

        var sessions = new HashSet<Guid>();
        long totalBytes = additionalCookieBytes;

        foreach (var cookie in cookies)
        {
            if (!cookie.Key.StartsWith(
                    AccountSessionSelector.CookiePrefix,
                    StringComparison.Ordinal))
            {
                continue;
            }

            totalBytes +=
                Encoding.UTF8.GetByteCount(cookie.Key) +
                Encoding.UTF8.GetByteCount(cookie.Value) +
                3L;

            if (totalBytes > MaximumAuthenticationCookieBytes)
            {
                return false;
            }

            var suffix = cookie.Key[
                AccountSessionSelector.CookiePrefix.Length..];

            if (suffix.Length >= 32 &&
                AccountSessionSelector.TryParse(
                    suffix[..32],
                    out var sessionId))
            {
                sessions.Add(sessionId);
            }
        }

        return sessions.Count < MaximumSessions;
    }
}
