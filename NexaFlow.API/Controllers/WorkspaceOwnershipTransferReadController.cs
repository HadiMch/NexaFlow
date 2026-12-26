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
public sealed class WorkspaceOwnershipTransferReadController(
    WorkspaceOwnershipTransferActorResolver actors,
    WorkspaceOwnershipTransferReadService transfers)
    : ControllerBase
{
    [HttpGet("pending")]
    [EnableRateLimiting(
        WorkspaceOwnershipTransferRateLimitingExtensions.ReadPolicy)]
    public async Task<IActionResult> GetPending(
        Guid workspaceId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await actors.ResolveAsync(HttpContext);

        if (actor is null)
        {
            return Unauthorized();
        }

        var transfer = await transfers.GetAsync(
            workspaceId, actor.UserId, ct);

        return transfer is null
            ? WorkspaceOwnershipTransferHttpResults.Unavailable()
            : Ok(transfer);
    }
}
