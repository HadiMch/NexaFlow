using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionCreationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<AccountSession> CreateAsync(
        string userId,
        string? userAgent,
        CancellationToken ct = default,
        bool isPersistent = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now.Add(AccountSessionAuthentication.GetLifetime(isPersistent)),
            IsPersistent = isPersistent,
            UserAgent = NormalizeUserAgent(userAgent)
        };

        db.AccountSessions.Add(session);

        await db.SaveChangesAsync(ct);

        return session;
    }

    private static string? NormalizeUserAgent(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var normalized = new string(
            userAgent
                .Where(character =>
                    !char.IsControl(character) &&
                    !char.IsSurrogate(character))
                .ToArray())
            .Trim();

        if (normalized.Length == 0)
        {
            return null;
        }

        return normalized.Length <= 512
            ? normalized
            : normalized[..512];
    }
}
