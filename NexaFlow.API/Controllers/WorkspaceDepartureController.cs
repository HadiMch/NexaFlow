using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces")]
public sealed class WorkspaceDepartureController(
    UserManager<ApplicationUser> userManager,
    WorkspaceMembershipService memberships)
    : ControllerBase
{
    [HttpDelete("{workspaceId:guid}/membership")]
    public async Task<IActionResult> LeaveWorkspace(
        Guid workspaceId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty)
        {
            return BadRequest();
        }

        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null || !currentUser.IsActive)
        {
            return Unauthorized();
        }

        var departed = await memberships.LeaveWorkspaceAsync(
            workspaceId, currentUser.Id, ct);

        if (!departed)
        {
            return Forbid();
        }

        return NoContent();
    }
}