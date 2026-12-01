using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspace-invitations")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class WorkspaceInvitationResponseController(
    UserManager<ApplicationUser> userManager,
    WorkspaceInvitationResponseService responses)
    : ControllerBase
{
    [HttpPost("{invitationId:guid}/respond")]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceInvitationRateLimitingExtensions.ResponsePolicy)]
    public async Task<IActionResult> Respond(
        Guid invitationId,
        [FromBody] RespondToWorkspaceInvitationDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (request.Accept is null)
        {
            return BadRequest();
        }

        var recipient = await userManager.GetUserAsync(User);

        if (recipient is null || !recipient.IsActive)
        {
            return Unauthorized();
        }

        var result = await responses.RespondAsync(
            invitationId,
            recipient.Id,
            request.Token,
            request.Accept.Value,
            ct);

        return result switch
        {
            WorkspaceInvitationResponseResult.Accepted =>
                Ok(new
                {
                    status = "Accepted"
                }),

            WorkspaceInvitationResponseResult.Declined =>
                Ok(new
                {
                    status = "Declined"
                }),

            WorkspaceInvitationResponseResult.InvalidInvitation =>
                BadRequest(new
                {
                    message = "The invitation is invalid or unavailable."
                }),

            WorkspaceInvitationResponseResult.AlreadyMember =>
                Conflict(new
                {
                    message = "You are already a workspace member."
                }),

            WorkspaceInvitationResponseResult.Conflict =>
                Conflict(new
                {
                    message = "The invitation has changed."
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError)
        };
    }
}
