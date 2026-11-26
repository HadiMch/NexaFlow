using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetAccountStateService(
    AppDbContext db)
{
    public Task<bool> IsCurrentAsync(
        PendingPasswordReset request,
        string? expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return Task.FromResult(false);
        }

        return db.Users
            .AsNoTracking()
            .AnyAsync(user =>
                user.Id == request.UserId &&
                user.IsActive &&
                user.EmailConfirmed &&
                user.Email == request.OriginalEmail &&
                user.SecurityStamp == expectedSecurityStamp &&
                user.PasswordHash != null &&
                user.PasswordHash != "",
                cancellationToken);
    }
}
