
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Security;

public sealed class WorkspaceAccessService
{
    private readonly AppDbContext _context;

    public WorkspaceAccessService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> HasAccessAsync(
        ClaimsPrincipal principal,
        Guid workspaceId,
        WorkspaceRole requiredRole = WorkspaceRole.Member,
        CancellationToken cancellationToken = default)
    {
        // Reject unauthenticated requests.
        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        // Reject invalid workspace identifiers.
        if (workspaceId == Guid.Empty)
        {
            return false;
        }

        // Reject invalid role requirements.
        if (!Enum.IsDefined(requiredRole))
        {
            return false;
        }

        // Never trust a user ID supplied in the request body.
        var userId = principal.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        // Verify membership against the database.
        var membership = await _context.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId &&
                m.User.IsActive &&
                m.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Select(m => new
            {
                m.Role
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (membership is null)
        {
            return false;
        }

        // Roles are ordered:
        // Member = 0, Admin = 1, Owner = 2.
        return Enum.IsDefined(membership.Role) &&
               membership.Role >= requiredRole;
    }
}
