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
public sealed class WorkspaceInvitationPreviewController(
    UserManager<ApplicationUser> userManager,
    WorkspaceInvitationPreviewService previews)
    : ControllerBase
{
    [HttpPost("{invitationId:guid}/preview")]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceInvitationRateLimitingExtensions.PreviewPolicy)]
    public async Task<IActionResult> Preview(
        Guid invitationId,
        [FromBody] PreviewWorkspaceInvitationDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var recipient = await userManager.GetUserAsync(User);

        if (recipient is null || !recipient.IsActive)
        {
            return Unauthorized();
        }

        var result = await previews.PreviewAsync(
            invitationId,
            recipient.Id,
            request.Token,
            ct);

        return result is null
            ? BadRequest(new
            {
                message = "The invitation is invalid or unavailable."
            })
            : Ok(result);
    }
}
