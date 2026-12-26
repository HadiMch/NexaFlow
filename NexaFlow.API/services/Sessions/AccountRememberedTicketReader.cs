using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountRememberedTicketReader(
    IOptionsMonitor<CookieAuthenticationOptions> options,
    TimeProvider timeProvider)
{
    public AuthenticationTicket? Read(
        HttpContext context,
        Guid sessionId)
    {
        if (sessionId == Guid.Empty)
            return null;

        var name = AccountSessionSelector.GetCookieName(sessionId);

        if (!AccountSessionCookieBounds.IsValid(
                context.Request.Cookies, name))
        {
            return null;
        }

        var manager = new ChunkingCookieManager();

        var protectedTicket = manager.GetRequestCookie(
            context, name);

        if (string.IsNullOrWhiteSpace(protectedTicket))
            return null;

        AuthenticationTicket? ticket;

        try
        {
            ticket = options
                .Get(IdentityConstants.ApplicationScheme)
                .TicketDataFormat
                .Unprotect(protectedTicket);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }

        if (ticket is null ||
            ticket.AuthenticationScheme !=
                IdentityConstants.ApplicationScheme ||
            ticket.Principal.Identity?.IsAuthenticated != true ||
            !ticket.Properties.IsPersistent ||
            ticket.Properties.AllowRefresh != false)
        {
            return null;
        }

        if (!AccountSessionAuthentication.TryGetSessionId(
                ticket.Properties, out var ticketSessionId) ||
            ticketSessionId != sessionId)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();

        if (ticket.Properties.IssuedUtc is not { } issued ||
            ticket.Properties.ExpiresUtc is not { } expires ||
            issued > now ||
            expires <= now ||
            expires <= issued ||
            expires - issued >
                AccountSessionAuthentication.PersistentLifetime)
        {
            return null;
        }

        return ticket;
    }
}
