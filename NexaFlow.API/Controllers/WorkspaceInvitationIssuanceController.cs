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
[Route("api/workspaces/{workspaceId:guid}/invitations")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class WorkspaceInvitationIssuanceController(
    UserManager<ApplicationUser> userManager,
    WorkspaceInvitationAvailabilityService availability,
    WorkspaceInvitationEligibilityService eligibility,
    IServiceProvider services)
    : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceInvitationRateLimitingExtensions.IssuancePolicy)]
    public async Task<IActionResult> CreateInvitation(
        Guid workspaceId,
        [FromBody] CreateWorkspaceInvitationDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await userManager.GetUserAsync(User);

        if (actor is null || !actor.IsActive)
        {
            return Unauthorized();
        }

        if (!availability.CanIssue())
        {
            if (!await eligibility.IsAuthorizedAsync(
                    workspaceId, actor.Id, ct))
            {
                return Forbid();
            }

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Workspace invitations are temporarily unavailable."
                });
        }

        var issuance = services.GetRequiredService<
            WorkspaceInvitationIssuanceService>();

        var result = await issuance.IssueAsync(
            workspaceId, actor.Id, request.Email, ct);

        return result switch
        {
            WorkspaceInvitationIssuanceResult.Created or
            WorkspaceInvitationIssuanceResult.Suppressed =>
                Accepted(new
                {
                    message = "Invitation request received."
                }),

            WorkspaceInvitationIssuanceResult.InvalidRequest =>
                BadRequest(new
                {
                    message = "Invalid invitation request."
                }),

            WorkspaceInvitationIssuanceResult.Forbidden =>
                Forbid(),

            WorkspaceInvitationIssuanceResult.Conflict =>
                Conflict(new
                {
                    message = "Please retry the invitation request."
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError)
        };
    }
}
