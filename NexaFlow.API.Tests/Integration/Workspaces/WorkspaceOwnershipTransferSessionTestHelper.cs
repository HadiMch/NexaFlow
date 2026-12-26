using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferSessionTestHelper
{
    public static async Task<Guid> CreateSessionAsync(
        AppDbContext db,
        string? userId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(userId) ||
            db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            return Guid.Empty;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(db.Database.GetConnectionString()!)
            .Options;

        await using var sessionDb = new AppDbContext(options);

        if (!await sessionDb.Users.AnyAsync(
                user => user.Id == userId, ct))
        {
            return Guid.Empty;
        }

        var now = DateTime.UtcNow;

        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now.AddHours(8)
        };

        sessionDb.AccountSessions.Add(session);

        await sessionDb.SaveChangesAsync(ct);

        return session.Id;
    }
}
