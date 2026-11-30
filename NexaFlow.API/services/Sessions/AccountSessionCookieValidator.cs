using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieValidator
{
    public static async Task ValidateAsync(
        CookieValidatePrincipalContext context)
    {
        var services = context.HttpContext.RequestServices;

        // Preserve ASP.NET Identity security stamp validation.
        await SecurityStampValidator.ValidatePrincipalAsync(context);

        context.ShouldRenew = false;

        if (context.Principal is null)
        {
            return;
        }

        var identityOptions = services
            .GetRequiredService<IOptions<IdentityOptions>>()
            .Value;

        var userId = context.Principal.FindFirst(
            identityOptions.ClaimsIdentity.UserIdClaimType)?.Value;

        if (string.IsNullOrWhiteSpace(userId) ||
            !AccountSessionAuthentication.TryGetSessionId(
                context.Properties,
                out var sessionId))
        {
            context.RejectPrincipal();
            return;
        }

        var validator = services
            .GetRequiredService<AccountSessionValidationService>();

        var valid = await validator.IsValidAsync(
            sessionId,
            userId,
            context.HttpContext.RequestAborted);

        if (!valid)
        {
            context.RejectPrincipal();
            return;
        }

        AccountSessionAuthenticatedContext.SetSessionId(
            context.HttpContext,
            sessionId);
    }
}
