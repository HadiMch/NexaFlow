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
public sealed class WorkspaceMemberAdditionController(
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess,
    WorkspaceMemberAdditionService additionService)
    : ControllerBase
{
    [HttpPost("{workspaceId:guid}/members")]
    public async Task<ActionResult<WorkspaceMemberResponseDto>>
        AddMember(
            Guid workspaceId,
            [FromBody] AddWorkspaceMemberDto request,
            CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.UserId))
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

        if (request.UserId == currentUser.Id)
        {
            return BadRequest(new
            {
                message = "You cannot add yourself."
            });
        }

        var result = await additionService.AddAsync(
            workspaceId,
            currentUser.Id,
            request.UserId,
            ct);

        if (result is null)
        {
            // Avoid disclosing account existence or membership.
            return Forbid();
        }

        return StatusCode(
            StatusCodes.Status201Created,
            result);
    }
}
