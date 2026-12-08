using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Passkeys;

public static class AccountPasskeyCredentialLock
{
    public static Task<AccountPasskey?> LockActiveAsync(
        AppDbContext db,
        byte[] credentialId,
        CancellationToken ct)
    {
        if (credentialId is null || credentialId.Length == 0)
            return Task.FromResult<AccountPasskey?>(null);

        return db.Set<AccountPasskey>()
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AccountPasskeys"
                WHERE "CredentialId" = {credentialId}
                  AND "RevokedAt" IS NULL
                FOR UPDATE
                """)
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);
    }
}