namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionStaleCookieMiddleware(
    RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        AccountSessionStaleCookieService staleCookieService)
    {
        var sessionIds = AccountSessionCookieInventory
            .GetSessionIds(context.Request.Cookies);

        var candidates = sessionIds.ToArray();

        if (AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out var authenticatedSessionId))
        {
            candidates = candidates
                .Where(id => id != authenticatedSessionId)
                .ToArray();
        }

        if (candidates.Length > 0)
        {
            var staleIds = await staleCookieService.FindStaleAsync(
                candidates,
                context.RequestAborted);

            foreach (var sessionId in staleIds)
            {
                var cookieName =
                    AccountSessionSelector.GetCookieName(sessionId);

                AccountSessionCookieWriter.Delete(
                    context,
                    cookieName,
                    CreateCookieOptions());
            }
        }

        await next(context);
    }

    private static CookieOptions CreateCookieOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true
        };
    }
}
