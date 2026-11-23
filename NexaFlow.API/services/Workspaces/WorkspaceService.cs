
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
            .Where(m => m.UserId == userId)
            .Select(m => new
            {
                m.WorkspaceId,
                m.Workspace.Name,
                m.Workspace.CreatedAt,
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
            CreatedAt = m.CreatedAt
        }).ToList();
    }

    public async Task<WorkspaceResponseDto> CreateAsync(
        string userId,
        string name,
        CancellationToken ct)
    {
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
            CreatedAt = now
        };

        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(membership);

        // EF Core saves both records atomically.
        await db.SaveChangesAsync(ct);

        return new WorkspaceResponseDto
        {
            Id = workspace.Id,
            Name = workspace.Name,
            Role = WorkspaceRole.Owner.ToString(),
            CreatedAt = workspace.CreatedAt
        };
    }

    public async Task<WorkspaceResponseDto?> RenameAsync(
        Guid workspaceId,
        string userId,
        string name,
        CancellationToken ct)
    {
        // Recheck Admin/Owner authorization in the UPDATE query.
        var updated = await db.Workspaces
            .Where(w => w.Id == workspaceId)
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
            return null;
        }

        return await db.WorkspaceMemberships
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
    }
}
