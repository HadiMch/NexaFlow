using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieBudgetGuard
{
    public static void EnsureCanIssue(
        HttpContext context,
        Guid sessionId,
        int ticketLength)
    {
        var additionalBytes =
            AccountSessionCookieSize.Calculate(
                sessionId,
                ticketLength);

        if (!AccountSessionCookieBudget.CanIssue(
                context.Request.Cookies,
                additionalBytes))
        {
            throw new AccountSessionCookieBudgetException();
        }
    }
}
