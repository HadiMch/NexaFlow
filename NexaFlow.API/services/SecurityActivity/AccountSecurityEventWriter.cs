using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountSecurityEventWriter(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public AccountSecurityEvent Add(
        string userId,
        AccountSecurityEventType type,
        Guid? sessionId = null,
        string? userAgent = null,
        int? affectedSessionCount = null,
        DateTimeOffset? lockoutEnd = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (userId.Length > 450)
        {
            throw new ArgumentException(
                "Invalid account identifier.",
                nameof(userId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid session identifier.",
                nameof(sessionId));
        }

        if (type == AccountSecurityEventType.OtherSessionsRevoked)
        {
            if (!affectedSessionCount.HasValue ||
                affectedSessionCount.Value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(affectedSessionCount));
            }
        }
        else if (affectedSessionCount.HasValue)
        {
            throw new ArgumentException(
                "Session count is not applicable to this event.",
                nameof(affectedSessionCount));
        }

        if (type == AccountSecurityEventType.AccountLocked)
        {
            if (!lockoutEnd.HasValue)
            {
                throw new ArgumentException(
                    "Lockout end is required for account lockout events.",
                    nameof(lockoutEnd));
            }
        }
        else if (lockoutEnd.HasValue)
        {
            throw new ArgumentException(
                "Lockout end is only applicable to account lockout events.",
                nameof(lockoutEnd));
        }

        var item = new AccountSecurityEvent
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            OccurredAt = timeProvider.GetUtcNow().UtcDateTime,
            SessionId = sessionId,
            UserAgent = NormalizeUserAgent(userAgent),
            AffectedSessionCount = affectedSessionCount,
            LockoutEnd = lockoutEnd?.ToUniversalTime()
        };

        db.AccountSecurityEvents.Add(item);

        return item;
    }

    private static string? NormalizeUserAgent(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = new string(value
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
