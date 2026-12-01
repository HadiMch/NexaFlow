using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationRecipientVerificationService(
    AppDbContext db)
{
    public Task<bool> IsEligibleAsync(
        string? userId,
        string? normalizedRecipientEmail,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450 ||
            userId.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(normalizedRecipientEmail) ||
            normalizedRecipientEmail.Length > 256 ||
            normalizedRecipientEmail.Any(char.IsControl))
        {
            return Task.FromResult(false);
        }

        return db.Users
            .AsNoTracking()
            .AnyAsync(user =>
                user.Id == userId &&
                user.IsActive &&
                user.EmailConfirmed &&
                user.NormalizedEmail == normalizedRecipientEmail,
                ct);
    }
}
