using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Extensions;

public static class AccountSessionCookieCleanupExtensions
{
    public static IApplicationBuilder UseAccountSessionCookieCleanup(
        this IApplicationBuilder app)
    {
        return app.UseMiddleware<AccountSessionStaleCookieMiddleware>();
    }
}