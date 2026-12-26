using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountRememberedSessionService(
    AppDbContext db,
    AccountRememberedTicketReader tickets,
    SignInManager<ApplicationUser> signInManager,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<RememberedAccountSessionDto>>
        ListAsync(
            HttpContext context,
            CancellationToken ct)
    {
        var ids = AccountSessionCookieInventory
            .GetSessionIds(context.Request.Cookies);

        if (ids.Count == 0 ||
            ids.Count > AccountSessionCookieBudget.MaximumSessions)
        {
            return [];
        }

        var candidates = ids.ToArray();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var sessions = await db.AccountSessions
            .AsNoTracking()
            .Where(session =>
                candidates.Contains(session.Id) &&
                session.IsPersistent &&
                session.RevokedAt == null &&
                session.CreatedAt <= now &&
                session.ExpiresAt > now)
            .OrderByDescending(session => session.LastSeenAt)
            .ToListAsync(ct);

        var results = new List<RememberedAccountSessionDto>();

        foreach (var session in sessions)
        {
            ct.ThrowIfCancellationRequested();

            var ticket = tickets.Read(context, session.Id);

            if (ticket is null ||
                ticket.Properties.IssuedUtc is not { } issued ||
                ticket.Properties.ExpiresUtc is not { } expires)
            {
                continue;
            }

            var createdAt = new DateTimeOffset(session.CreatedAt);
            var expiresAt = new DateTimeOffset(session.ExpiresAt);

            if ((issued - createdAt).Duration() >= TimeSpan.FromSeconds(1) ||
                (expires - expiresAt).Duration() >= TimeSpan.FromSeconds(1) ||
                session.ExpiresAt - session.CreatedAt >
                    AccountSessionAuthentication.PersistentLifetime)
            {
                continue;
            }

            var account = await signInManager
                .ValidateSecurityStampAsync(ticket.Principal);

            if (account is null ||
                account.Id != session.UserId ||
                !account.IsActive ||
                !account.EmailConfirmed ||
                string.IsNullOrWhiteSpace(account.Email) ||
                await signInManager.UserManager.IsLockedOutAsync(account))
            {
                continue;
            }

            results.Add(new RememberedAccountSessionDto
            {
                SessionId = session.Id.ToString("N"),
                Email = account.Email,
                ExpiresAt = session.ExpiresAt
            });
        }

        return results;
    }
}
