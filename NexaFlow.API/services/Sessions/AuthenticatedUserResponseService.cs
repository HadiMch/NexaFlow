using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Sessions;

public sealed class AuthenticatedUserResponseService(
    AppDbContext db)
{
    public async Task<AuthenticatedUserDto> BuildAsync(
        ApplicationUser user,
        CancellationToken ct)
    {
        var memberships = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(membership =>
                membership.UserId == user.Id &&
                membership.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active)
            .Select(membership => new
            {
                membership.WorkspaceId,
                membership.Workspace.Name,
                membership.Role
            })
            .OrderBy(membership => membership.Name)
            .ToListAsync(ct);

        return new AuthenticatedUserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            HasProfilePhoto = user.ProfilePhotoId.HasValue,
            ProfilePhotoUpdatedAt = user.ProfilePhotoUpdatedAt,
            PreferredWorkspaceId = memberships.Any(membership =>
                membership.WorkspaceId == user.PreferredWorkspaceId)
                    ? user.PreferredWorkspaceId
                    : null,
            Workspaces = memberships
                .Select(membership => new UserWorkspaceDto
                {
                    Id = membership.WorkspaceId,
                    Name = membership.Name,
                    Role = membership.Role.ToString()
                })
                .ToList()
        };
    }
}
