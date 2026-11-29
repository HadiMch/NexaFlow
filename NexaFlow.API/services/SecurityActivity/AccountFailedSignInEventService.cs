using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountFailedSignInEventService(
    AppDbContext db,
    AccountSecurityEventWriter eventWriter,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan RecordingInterval =
        TimeSpan.FromMinutes(5);

    public async Task<bool> RecordAsync(
        string userId,
        string? userAgent,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {userId}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        if (accounts.Count != 1)
        {
            return false;
        }

        var cutoff = timeProvider.GetUtcNow()
            .UtcDateTime.Subtract(RecordingInterval);

        var recentlyRecorded = await db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == userId &&
                item.Type == AccountSecurityEventType.SignInFailed &&
                item.OccurredAt > cutoff,
                ct);

        if (recentlyRecorded)
        {
            return false;
        }

        eventWriter.Add(
            userId,
            AccountSecurityEventType.SignInFailed,
            userAgent: userAgent);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        return true;
    }
}
