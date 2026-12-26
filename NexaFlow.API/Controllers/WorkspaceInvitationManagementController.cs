using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/invitations")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
[EnableRateLimiting(
    WorkspaceInvitationRateLimitingExtensions.ManagementPolicy)]
public sealed class WorkspaceInvitationManagementController(
    UserManager<ApplicationUser> userManager,
    WorkspaceInvitationReadService invitations,
    WorkspaceInvitationRevocationService revocation)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetInvitations(
        Guid workspaceId,
        CancellationToken ct,
        [FromQuery] int limit = 100,
        [FromQuery] int offset = 0)
    {
        Response.Headers.CacheControl = "no-store";

        if (workspaceId == Guid.Empty ||
            limit is < 1 or > 100 ||
            offset is < 0 or > 100000)
        {
            return BadRequest();
        }

        var actor = await userManager.GetUserAsync(User);

        if (actor is null || !actor.IsActive)
        {
            return Unauthorized();
        }

        var result = await invitations.GetAsync(
            workspaceId, actor.Id, limit, ct, offset);

        return result is null
            ? Forbid()
            : Ok(result);
    }

    [HttpDelete("{invitationId:guid}")]
    public async Task<IActionResult> RevokeInvitation(
        Guid workspaceId,
        Guid invitationId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await userManager.GetUserAsync(User);

        if (actor is null || !actor.IsActive)
        {
            return Unauthorized();
        }

        var result = await revocation.RevokeAsync(
            workspaceId, invitationId, actor.Id, ct);

        return result switch
        {
            WorkspaceInvitationRevocationResult.Revoked =>
                NoContent(),

            WorkspaceInvitationRevocationResult.InvalidRequest =>
                BadRequest(),

            WorkspaceInvitationRevocationResult.Forbidden =>
                Forbid(),

            WorkspaceInvitationRevocationResult.Unavailable =>
                NotFound(),

            WorkspaceInvitationRevocationResult.Conflict =>
                Conflict(new
                {
                    message = "The invitation has changed."
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError)
        };
    }
}
