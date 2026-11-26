using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetCancellationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> CancelAsync(
        Guid requestId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (requestId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid request identifier is required.",
                nameof(requestId));
        }

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450)
        {
            throw new ArgumentException(
                "A valid account identifier is required.",
                nameof(userId));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var affectedRows = await db.PendingPasswordResets
            .Where(request =>
                request.Id == requestId &&
                request.UserId == userId &&
                request.ConsumedAt == null &&
                request.CancelledAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        request => request.CancelledAt,
                        request => (DateTime?)(
                            now < request.CreatedAt
                                ? request.CreatedAt
                                : now))
                    .SetProperty(
                        request => request.ConcurrencyStamp,
                        stamp),
                cancellationToken);

        return affectedRows == 1;
    }
}
