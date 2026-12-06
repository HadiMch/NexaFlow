
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Security;

public sealed class WorkspaceRequestContext(
    IHttpContextAccessor httpContextAccessor,
    AppDbContext dbContext)
{
    // Existing callers continue requiring Member access.
    public Task<Guid> GetRequiredWorkspaceIdAsync(
        CancellationToken cancellationToken = default)
    {
        return GetRequiredWorkspaceIdAsync(
            WorkspaceRole.Member,
            cancellationToken);
    }

    // Operations requiring elevated permissions use this overload.
    public async Task<Guid> GetRequiredWorkspaceIdAsync(
        WorkspaceRole requiredRole,
        CancellationToken cancellationToken = default)
    {
        var context = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException(
                "No active HTTP request.");

        var principal = context.User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            throw new BadHttpRequestException(
                "Authentication required.",
                StatusCodes.Status401Unauthorized);
        }

        var userId = principal.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new BadHttpRequestException(
                "Authentication required.",
                StatusCodes.Status401Unauthorized);
        }

        var headers = context.Request.Headers;

        if (!headers.TryGetValue(
                "X-Workspace-Id", out var values)
            || values.Count != 1
            || !Guid.TryParse(values[0], out var workspaceId)
            || workspaceId == Guid.Empty)
        {
            throw new BadHttpRequestException(
                "A valid X-Workspace-Id is required.",
                StatusCodes.Status400BadRequest);
        }

        // Invalid role requirements must never grant access.
        if (!Enum.IsDefined(requiredRole))
        {
            throw new BadHttpRequestException(
                "Workspace access denied.",
                StatusCodes.Status403Forbidden);
        }

        // Fetch the role from the database, never from
        // a client-supplied claim or request field.
        var actualRole = await dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == userId &&
                m.User.IsActive &&
                m.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Select(m => (WorkspaceRole?)m.Role)
            .SingleOrDefaultAsync(cancellationToken);

        if (actualRole is null ||
            !Enum.IsDefined(actualRole.Value) ||
            actualRole.Value < requiredRole)
        {
            throw new BadHttpRequestException(
                "Workspace access denied.",
                StatusCodes.Status403Forbidden);
        }

        return workspaceId;
    }
}
