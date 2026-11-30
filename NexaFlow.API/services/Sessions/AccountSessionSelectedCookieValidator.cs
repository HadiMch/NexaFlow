using Microsoft.AspNetCore.Authentication.Cookies;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionSelectedCookieValidator
{
    public static async Task ValidateAsync(
        CookieValidatePrincipalContext context)
    {
        if (!AccountSessionTicketBinding.IsValid(
                context.HttpContext,
                context.Properties))
        {
            context.RejectPrincipal();
            context.ShouldRenew = false;
            return;
        }

        await AccountSessionCookieValidator.ValidateAsync(context);
    }
}
