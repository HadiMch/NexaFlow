using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/workspace-ownership-transfers")]
public sealed class WorkspaceOwnershipTransferDeclineController(
    WorkspaceOwnershipTransferActorResolver actors,
    WorkspaceOwnershipTransferProtectedResponseService responses)
    : ControllerBase
{
    [HttpPost("{transferId:guid}/decline")]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceOwnershipTransferRateLimitingExtensions.ManagementPolicy)]
    public async Task<IActionResult> Decline(
        Guid transferId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await actors.ResolveAsync(HttpContext);

        if (actor is null)
        {
            return Unauthorized();
        }

        var result = await responses.DeclineAsync(
            transferId,
            actor.UserId,
            actor.SessionId,
            ct);

        return WorkspaceOwnershipTransferHttpResults.Response(result);
    }
}
