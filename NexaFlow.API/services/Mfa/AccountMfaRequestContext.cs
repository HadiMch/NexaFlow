using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaRequestContext(
    string userId,
    Guid sessionId,
    string securityStamp)
{
    public string UserId { get; } = userId;

    public Guid SessionId { get; } = sessionId;

    public string SecurityStamp { get; } = securityStamp;

    public static async Task<AccountMfaRequestContext?> ReadAsync(
        HttpContext context,
        UserManager<ApplicationUser> users,
        IdentityOptions options)
    {
        var principal = context.User;

        if (principal.Identity?.IsAuthenticated != true ||
            !AccountSessionAuthenticatedContext.TryGetSessionId(
                context, out var sessionId))
        {
            return null;
        }

        var stamp = principal.FindFirstValue(
            options.ClaimsIdentity.SecurityStampClaimType);

        var user = await users.GetUserAsync(principal);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(stamp) ||
            !string.Equals(
                stamp,
                user.SecurityStamp,
                StringComparison.Ordinal))
        {
            return null;
        }

        return new AccountMfaRequestContext(
            user.Id,
            sessionId,
            stamp);
    }
}
