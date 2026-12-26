using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/workspace-ownership-transfers")]
public sealed class WorkspaceOwnershipTransferAcceptanceController(
    WorkspaceOwnershipTransferActorResolver actors,
    WorkspaceOwnershipTransferProtectedResponseService responses)
    : ControllerBase
{
    [HttpPost("{transferId:guid}/accept")]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceOwnershipTransferRateLimitingExtensions
            .SensitiveOperationPolicy)]
    public async Task<IActionResult> Accept(
        Guid transferId,
        AcceptWorkspaceOwnershipTransferDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await actors.ResolveAsync(HttpContext);

        if (actor is null)
        {
            return Unauthorized();
        }

        var result = await responses.AcceptAsync(
            transferId,
            actor.UserId,
            request.Password,
            actor.SessionId,
            ct);

        if (result.PasswordStatus !=
            WorkspaceOwnershipTransferPasswordStatus.Verified)
        {
            return WorkspaceOwnershipTransferHttpResults
                .PasswordFailure(result.PasswordStatus);
        }

        return result.Response.HasValue
            ? WorkspaceOwnershipTransferHttpResults.Response(
                result.Response.Value)
            : WorkspaceOwnershipTransferHttpResults.Unavailable();
    }
}
