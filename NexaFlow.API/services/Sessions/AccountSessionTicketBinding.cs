using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionTicketBinding
{
    public static bool IsValid(
        HttpContext context,
        AuthenticationProperties? properties)
    {
        if (!AccountSessionRequestSelector.TryGetSessionId(
                context,
                out var selectedSessionId))
        {
            return false;
        }

        if (!AccountSessionAuthentication.TryGetSessionId(
                properties,
                out var authenticatedSessionId))
        {
            return false;
        }

        return selectedSessionId == authenticatedSessionId;
    }
}
