using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionAuditedRevocationService(
    AppDbContext db,
    AccountSessionRevocationService revocation,
    AccountSecurityEventWriter eventWriter)
{
    public async Task<bool> RevokeAsync(
        string userId,
        Guid sessionId,
        string reason,
        CancellationToken ct = default)
    {
        var eventType = reason switch
        {
            AccountSessionRevocationReasons.Logout =>
                AccountSecurityEventType.SignedOut,

            AccountSessionRevocationReasons.UserRequested =>
                AccountSecurityEventType.SessionRevoked,

            _ => throw new ArgumentException(
                "Unsupported audited revocation reason.",
                nameof(reason))
        };

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var revoked = await revocation.RevokeAsync(
            userId,
            sessionId,
            reason,
            ct);

        if (!revoked)
        {
            return false;
        }

        eventWriter.Add(userId, eventType, sessionId);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        return true;
    }

    public async Task<int> RevokeOthersAsync(
        string userId,
        Guid currentSessionId,
        CancellationToken ct = default)
    {
        if (currentSessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid current session is required.",
                nameof(currentSessionId));
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var affected = await revocation.RevokeAllAsync(
            userId,
            AccountSessionRevocationReasons.RevokeOthers,
            currentSessionId,
            ct);

        if (affected > 0)
        {
            eventWriter.Add(
                userId,
                AccountSecurityEventType.OtherSessionsRevoked,
                currentSessionId,
                affectedSessionCount: affected);

            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(CancellationToken.None);

        return affected;
    }
}
