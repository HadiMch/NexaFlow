
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceService(AppDbContext db)
{
    public async Task<IReadOnlyList<WorkspaceResponseDto>>
        GetAllAsync(
            string userId,
            CancellationToken ct)
    {
        var memberships = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.UserId == userId &&
                (m.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active ||
                 (m.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.PendingDeletion &&
                  m.Role == WorkspaceRole.Owner)))
            .Select(m => new
            {
                m.WorkspaceId,
                m.Workspace.Name,
                m.Workspace.CreatedAt,
                m.Workspace.LifecycleStatus,
                m.Workspace.DeletionRequestedAt,
                m.Workspace.PurgeEligibleAt,
                m.Role
            })
            .OrderBy(m => m.Name)
            .ThenBy(m => m.WorkspaceId)
            .ToListAsync(ct);

        return memberships.Select(m => new WorkspaceResponseDto
        {
            Id = m.WorkspaceId,
            Name = m.Name,
            Role = m.Role.ToString(),
            CreatedAt = m.CreatedAt,
            LifecycleStatus = m.LifecycleStatus.ToString(),
            DeletionRequestedAt = m.DeletionRequestedAt,
            PurgeEligibleAt = m.PurgeEligibleAt
        }).ToList();
    }

    public async Task<WorkspaceResponseDto?> CreateAsync(
        string userId,
        string name,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Workspace creation requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        try
        {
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

            if (accounts.Count != 1 || !accounts[0].IsActive)
                return null;

            var now = DateTime.UtcNow;

            var workspace = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = name,
                CreatedAt = now
            };

            var membership = new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = userId,
                Role = WorkspaceRole.Owner,
                NormalizedWorkspaceName = WorkspaceNameNormalizer.Normalize(name),
                CreatedAt = now
            };

            db.Workspaces.Add(workspace);
            db.WorkspaceMemberships.Add(membership);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            return new WorkspaceResponseDto
            {
                Id = workspace.Id,
                Name = workspace.Name,
                Role = WorkspaceRole.Owner.ToString(),
                CreatedAt = workspace.CreatedAt
            };
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    public async Task<WorkspaceResponseDto?> RenameAsync(
        Guid workspaceId,
        string userId,
        string name,
        CancellationToken ct)
    {
        var normalizedName = WorkspaceNameNormalizer.Normalize(name);

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var updated = await db.Workspaces
            .Where(w =>
                w.Id == workspaceId &&
                w.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Where(w => db.WorkspaceMemberships.Any(m =>
                m.WorkspaceId == w.Id &&
                m.UserId == userId &&
                m.User.IsActive &&
                (m.Role == WorkspaceRole.Admin ||
                 m.Role == WorkspaceRole.Owner)))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    w => w.Name, name),
                ct);

        if (updated == 0)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        // Keep the actual owner's normalized name synchronized.
        // Admins may rename workspaces without being the owner.
        var ownerUpdated = await db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.Role == WorkspaceRole.Owner)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    m => m.NormalizedWorkspaceName,
                    normalizedName),
                ct);

        if (ownerUpdated > 1)
        {
            throw new DbUpdateConcurrencyException(
                "Workspace has multiple owner memberships.");
        }

        var response = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId)
            .Select(m => new
            {
                m.WorkspaceId,
                m.Workspace.Name,
                m.Workspace.CreatedAt,
                m.Role
            })
            .Select(m => new WorkspaceResponseDto
            {
                Id = m.WorkspaceId,
                Name = m.Name,
                Role = m.Role.ToString(),
                CreatedAt = m.CreatedAt
            })
            .SingleOrDefaultAsync(ct);

        await transaction.CommitAsync(ct);

        return response;
    }
}
