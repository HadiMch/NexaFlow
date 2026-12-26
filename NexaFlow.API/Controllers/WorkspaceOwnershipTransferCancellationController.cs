using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/workspaces/{workspaceId:guid}/ownership-transfers")]
public sealed class WorkspaceOwnershipTransferCancellationController(
    WorkspaceOwnershipTransferActorResolver actors,
    WorkspaceOwnershipTransferCancellationService cancellations)
    : ControllerBase
{
    [HttpPost("{transferId:guid}/cancel")]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceOwnershipTransferRateLimitingExtensions.ManagementPolicy)]
    public async Task<IActionResult> Cancel(
        Guid workspaceId,
        Guid transferId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await actors.ResolveAsync(HttpContext);

        if (actor is null)
        {
            return Unauthorized();
        }

        var result = await cancellations.CancelAsync(
            workspaceId,
            transferId,
            actor.UserId,
            actor.SessionId,
            ct);

        return result switch
        {
            WorkspaceOwnershipTransferCancellationResult.Cancelled =>
                NoContent(),

            WorkspaceOwnershipTransferCancellationResult.InvalidRequest =>
                BadRequest(new { message = "Invalid request." }),

            WorkspaceOwnershipTransferCancellationResult.Conflict =>
                WorkspaceOwnershipTransferHttpResults.Conflict(),

            _ => WorkspaceOwnershipTransferHttpResults.Unavailable()
        };
    }
}
