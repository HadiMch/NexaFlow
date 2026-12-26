using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Sessions;

internal static class AccountSessionSignInCookieIssuer
{
    public static async Task<bool> IssueAsync(
        ApplicationUser user,
        AccountSession session,
        SignInManager<ApplicationUser> signInManager,
        AccountSessionRevocationService revocation)
    {
        var properties = new AuthenticationProperties
        {
            IsPersistent = session.IsPersistent,
            AllowRefresh = false,
            IssuedUtc = new DateTimeOffset(session.CreatedAt),
            ExpiresUtc = new DateTimeOffset(session.ExpiresAt)
        };

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] =
            session.Id.ToString("D");

        try
        {
            AccountSessionCookieIssuance.SetSessionId(
                signInManager.Context,
                session.Id);

            AccountSessionCookieIssuance.SetExpiration(
                signInManager.Context,
                new DateTimeOffset(session.ExpiresAt));

            await signInManager.SignInAsync(user, properties);

            return true;
        }
        catch
        {
            await revocation.RevokeAsync(
                user.Id,
                session.Id,
                AccountSessionRevocationReasons.SecurityChange,
                CancellationToken.None);

            throw;
        }
    }
}
