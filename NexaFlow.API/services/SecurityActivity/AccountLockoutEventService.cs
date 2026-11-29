using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountLockoutEventService(
    AppDbContext db,
    AccountSecurityEventWriter eventWriter)
{
    public async Task<bool> RecordAsync(
        string userId,
        DateTimeOffset lockoutEnd,
        string? userAgent,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        lockoutEnd = lockoutEnd.ToUniversalTime();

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

        if (accounts.Count != 1 ||
            accounts[0].LockoutEnd != lockoutEnd)
        {
            return false;
        }

        var alreadyRecorded = await db.AccountSecurityEvents
            .AsNoTracking()
            .AnyAsync(item =>
                item.UserId == userId &&
                item.Type == AccountSecurityEventType.AccountLocked &&
                item.LockoutEnd == lockoutEnd,
                ct);

        if (alreadyRecorded)
        {
            return false;
        }

        eventWriter.Add(
            userId,
            AccountSecurityEventType.AccountLocked,
            userAgent: userAgent,
            lockoutEnd: lockoutEnd);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        return true;
    }
}
