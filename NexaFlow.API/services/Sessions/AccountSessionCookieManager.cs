using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionCookieManager : ICookieManager
{
    private readonly ChunkingCookieManager _inner = new();

    public string? GetRequestCookie(
        HttpContext context,
        string key)
    {
        if (!AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var sessionId))
        {
            return null;
        }

        var name = AccountSessionSelector.GetCookieName(sessionId);

        if (!AccountSessionCookieBounds.IsValid(
                context.Request.Cookies,
                name))
        {
            return null;
        }

        return _inner.GetRequestCookie(context, name);
    }

    public void AppendResponseCookie(
        HttpContext context,
        string key,
        string? value,
        CookieOptions options)
    {
        if (!AccountSessionCookieIssuance.TryGetSessionId(
                context,
                out var sessionId))
        {
            throw new InvalidOperationException(
                "Authentication cookie issuance requires a server-selected session.");
        }

        if (string.IsNullOrEmpty(value))
        {
            throw new ArgumentException(
                "An authentication ticket is required.",
                nameof(value));
        }

        AccountSessionCookieBudgetGuard.EnsureCanIssue(
            context,
            sessionId,
            value.Length);

        AccountSessionCookieWriter.Append(
            context,
            AccountSessionSelector.GetCookieName(sessionId),
            value,
            options);
    }

    public void DeleteCookie(
        HttpContext context,
        string key,
        CookieOptions options)
    {
        if (!AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var sessionId))
        {
            return;
        }

        AccountSessionCookieWriter.Delete(
            context,
            AccountSessionSelector.GetCookieName(sessionId),
            options);
    }
}
