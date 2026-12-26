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
public sealed class WorkspacesController(
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess,
    WorkspaceService workspaceService,
    WorkspaceDeletionRequestService deletionService,
    WorkspaceRestorationService restorationService)
    : ControllerBase
{
    // GET: api/workspaces
    [HttpGet]
    public async Task<ActionResult<
        IReadOnlyList<WorkspaceResponseDto>>> GetAll(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await workspaceService.GetAllAsync(
            user.Id,
            ct);

        return Ok(result);
    }

    // POST: api/workspaces
    [HttpPost]
    public async Task<ActionResult<WorkspaceResponseDto>> Create(
        [FromBody] CreateWorkspaceRequestDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new
            {
                message = "Workspace name is required."
            });
        }

        if (name.Length > 120)
        {
            return BadRequest(new
            {
                message =
                    "Workspace name cannot exceed 120 characters."
            });
        }

        WorkspaceResponseDto? response;
        try
        {
            response = await workspaceService.CreateAsync(
                user.Id,
                name,
                ct);
        }
        catch (Exception exception) when (
            NexaFlow.API.Services.Workspaces.WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsWorkspaceNameConflict(exception))
        {
            return Conflict(new
            {
                message = "You already own a workspace with this name."
            });
        }

        if (response is null)
        {
            return Unauthorized();
        }

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }

    // PATCH: api/workspaces/{workspaceId}
    [HttpPatch("{workspaceId:guid}")]
    public async Task<ActionResult<WorkspaceResponseDto>> Update(
        Guid workspaceId,
        [FromBody] UpdateWorkspaceRequestDto request,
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

        // The route ID is authoritative, not X-Workspace-Id.
        var authorized = await workspaceAccess.HasAccessAsync(
            User,
            workspaceId,
            WorkspaceRole.Admin,
            ct);

        if (!authorized)
        {
            return Forbid();
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 120)
        {
            return BadRequest(new
            {
                message =
                    "Workspace name must contain 1-120 characters."
            });
        }

        // Service rechecks membership within the UPDATE query.
        WorkspaceResponseDto? response;
        try
        {
            response = await workspaceService.RenameAsync(
                workspaceId,
                user.Id,
                name,
                ct);
        }
        catch (Exception exception) when (
            NexaFlow.API.Services.Workspaces.WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsWorkspaceNameConflict(exception))
        {
            return Conflict(new
            {
                message = "You already own a workspace with this name."
            });
        }

        if (response is null)
        {
            // Do not reveal workspace existence.
            return Forbid();
        }

        return Ok(response);
    }

    // DELETE: api/workspaces/{workspaceId}
    [HttpDelete("{workspaceId:guid}")]
    public async Task<IActionResult> RequestDeletion(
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

        var result = await deletionService.RequestAsync(
            workspaceId,
            user.Id,
            ct);

        if (result is null)
        {
            return Forbid();
        }

        return Accepted(result);
    }
    [HttpPost("{workspaceId:guid}/restore")]
    public async Task<IActionResult> Restore(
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

        var result = await restorationService.RestoreAsync(
            workspaceId,
            user.Id,
            ct);

        if (result is null)
        {
            return Forbid();
        }

        return Ok(result);
    }
}
