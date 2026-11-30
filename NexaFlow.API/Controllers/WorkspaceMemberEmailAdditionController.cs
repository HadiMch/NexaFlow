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
public sealed class WorkspaceMemberEmailAdditionController(
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess,
    WorkspaceMemberEmailAdditionService additionService)
    : ControllerBase
{
    [HttpPost("{workspaceId:guid}/members/by-email")]
    public async Task<ActionResult<WorkspaceMemberResponseDto>>
        AddMember(
            Guid workspaceId,
            [FromBody] AddWorkspaceMemberByEmailDto request,
            CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest();
        }

        var actor = await userManager.GetUserAsync(User);

        if (actor is null || !actor.IsActive)
        {
            return Unauthorized();
        }

        if (!await workspaceAccess.HasAccessAsync(
                User,
                workspaceId,
                WorkspaceRole.Owner,
                ct))
        {
            return Forbid();
        }

        var normalizedEmail =
            userManager.NormalizeEmail(request.Email.Trim());

        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return BadRequest();
        }

        var result = await additionService.AddAsync(
            workspaceId,
            actor.Id,
            normalizedEmail,
            ct);

        if (result is null)
        {
            return Forbid();
        }

        return StatusCode(
            StatusCodes.Status201Created,
            result);
    }
}
