using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class EmailChangeRequestConsumer(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> ConsumeAsync(
        PendingEmailChange request,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Email change consumption requires " +
                "an active database transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var concurrencyStamp = Guid.NewGuid();

        var affectedRows = await db.PendingEmailChanges
            .Where(item =>
                item.Id == request.Id &&
                item.UserId == request.UserId &&
                item.ConcurrencyStamp ==
                    request.ConcurrencyStamp &&
                item.CancelledAt == null &&
                item.ConsumedAt == null &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.ConsumedAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        concurrencyStamp),
                cancellationToken);

        return affectedRows == 1;
    }
}