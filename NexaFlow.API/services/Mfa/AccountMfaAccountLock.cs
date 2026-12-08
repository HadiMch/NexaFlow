using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaAccountLock(AppDbContext db)
{
    public async Task<ApplicationUser?> AcquireAsync(
        string userId,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "MFA account locking requires a transaction.");
        }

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
            return null;

        var account = await db.Users
            .SingleAsync(item => item.Id == userId, ct);

        await db.Entry(account).ReloadAsync(ct);

        return db.Entry(account).State == EntityState.Detached
            ? null
            : account;
    }
}
