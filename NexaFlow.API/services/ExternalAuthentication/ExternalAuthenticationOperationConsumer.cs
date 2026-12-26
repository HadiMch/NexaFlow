using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationOperationConsumer(
    AppDbContext db,
    ExternalAuthenticationTokenService tokens,
    TimeProvider timeProvider)
{
    public async Task<ExternalAuthenticationOperation?> ConsumeAsync(
        string provider,
        string? state,
        string? browserBinding,
        CancellationToken ct)
    {
        if (!ExternalAuthenticationProviders.IsSupported(provider) ||
            !tokens.TryHash(state, out var stateHash) ||
            !tokens.TryHash(browserBinding, out var browserHash))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();

        var eligible = db.ExternalAuthenticationOperations
            .Where(x =>
                x.Provider == provider &&
                x.StateHash == stateHash &&
                x.BrowserBindingHash == browserHash &&
                x.ConsumedAt == null &&
                x.CreatedAt <= now &&
                x.ExpiresAt > now);

        var operation = await eligible
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        if (operation is null ||
            !Enum.IsDefined(operation.Purpose) ||
            !ExternalAuthenticationReturnPath.IsAllowed(
                operation.ReturnPath))
        {
            return null;
        }

        var updated = await eligible
            .Where(x => x.Id == operation.Id)
            .ExecuteUpdateAsync(
                update => update.SetProperty(
                    x => x.ConsumedAt, now),
                ct);

        if (updated != 1)
            return null;

        operation.ConsumedAt = now;

        return operation;
    }
}
