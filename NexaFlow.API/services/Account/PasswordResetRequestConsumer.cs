using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetRequestConsumer(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> ConsumeAsync(
        PendingPasswordReset request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Password reset consumption requires " +
                "an active database transaction.");
        }

        if (request.Id == Guid.Empty ||
            request.ConcurrencyStamp == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.UserId))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var affectedRows = await db.PendingPasswordResets
            .Where(item =>
                item.Id == request.Id &&
                item.UserId == request.UserId &&
                item.ConcurrencyStamp == request.ConcurrencyStamp &&
                item.OriginalEmail == request.OriginalEmail &&
                item.TokenHash == request.TokenHash &&
                item.ConsumedAt == null &&
                item.CancelledAt == null &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.ConsumedAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        stamp),
                cancellationToken);

        return affectedRows == 1;
    }
}
