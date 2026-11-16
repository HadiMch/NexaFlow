
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Security;

public sealed class WorkspaceRequestContext(
    IHttpContextAccessor httpContextAccessor,
    AppDbContext dbContext)
{
    public async Task<Guid> GetRequiredWorkspaceIdAsync(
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

        var isMember = await dbContext.WorkspaceMemberships
            .AsNoTracking()
            .AnyAsync(
                membership =>
                    membership.WorkspaceId == workspaceId
                    && membership.UserId == userId
                    && membership.User.IsActive,
                cancellationToken);

        if (!isMember)
        {
            throw new BadHttpRequestException(
                "Workspace access denied.",
                StatusCodes.Status403Forbidden);
        }

        return workspaceId;
    }
}
