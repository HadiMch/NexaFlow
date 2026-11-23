
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces")]
public sealed class WorkspaceMembersController(
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess,
    WorkspaceMembershipService memberships)
    : ControllerBase
{
    [HttpGet("{workspaceId:guid}/members")]
    public async Task<ActionResult<
        IReadOnlyList<WorkspaceMemberResponseDto>>> GetMembers(
        Guid workspaceId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "A valid workspace ID is required."
            });
        }

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var authorized = await workspaceAccess.HasAccessAsync(
            User,
            workspaceId,
            WorkspaceRole.Admin,
            ct);

        if (!authorized)
        {
            return Forbid();
        }

        var result = await memberships.GetMembersAsync(
            workspaceId, ct);

        return Ok(result);
    }

    [HttpPatch("{workspaceId:guid}/members/{userId}/role")]
    public async Task<ActionResult<WorkspaceMemberResponseDto>>
        UpdateMemberRole(
            Guid workspaceId,
            string userId,
            [FromBody] UpdateWorkspaceMemberRoleDto request,
            CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest(new
            {
                message = "Valid workspace and user IDs are required."
            });
        }

        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null || !currentUser.IsActive)
        {
            return Unauthorized();
        }

        var authorized = await workspaceAccess.HasAccessAsync(
            User,
            workspaceId,
            WorkspaceRole.Owner,
            ct);

        if (!authorized)
        {
            return Forbid();
        }

        if (userId == currentUser.Id)
        {
            return BadRequest(new
            {
                message = "You cannot change your own role."
            });
        }

        var requestedRole = request.Role?.Trim();

        WorkspaceRole newRole;

        if (string.Equals(
            requestedRole,
            nameof(WorkspaceRole.Member),
            StringComparison.OrdinalIgnoreCase))
        {
            newRole = WorkspaceRole.Member;
        }
        else if (string.Equals(
            requestedRole,
            nameof(WorkspaceRole.Admin),
            StringComparison.OrdinalIgnoreCase))
        {
            newRole = WorkspaceRole.Admin;
        }
        else
        {
            return BadRequest(new
            {
                message = "Role must be Member or Admin."
            });
        }

        var result = await memberships.UpdateRoleAsync(
            workspaceId,
            currentUser.Id,
            userId,
            newRole,
            ct);

        if (result is null)
        {
            return Forbid();
        }

        return Ok(result);
    }
}
