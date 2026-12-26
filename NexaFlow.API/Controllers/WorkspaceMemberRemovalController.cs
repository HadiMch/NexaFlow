using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces")]
public sealed class WorkspaceMemberRemovalController(
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess,
    WorkspaceMembershipService memberships)
    : ControllerBase
{
    [HttpDelete("{workspaceId:guid}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(
        Guid workspaceId,
        string userId,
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
                    WorkspaceRole.Admin,
                    ct);

        if (!authorized)
        {
            return Forbid();
        }

        if (userId == currentUser.Id)
        {
            return BadRequest(new
            {
                message = "You cannot remove yourself."
            });
        }

        var removed = await memberships.RemoveMemberAsync(
                    workspaceId,
                    currentUser.Id,
                    userId,
                    ct);

        if (!removed)
        {
            // Do not disclose target membership or workspace existence.
            return Forbid();
        }

        return NoContent();
    }
}
