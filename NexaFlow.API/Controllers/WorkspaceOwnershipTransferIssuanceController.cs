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
[Route("api/workspaces/{workspaceId:guid}/ownership-transfers")]
public sealed class WorkspaceOwnershipTransferIssuanceController(
    WorkspaceOwnershipTransferActorResolver actors,
    WorkspaceOwnershipTransferProtectedIssuanceService issuance)
    : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(4096)]
    [EnableRateLimiting(
        WorkspaceOwnershipTransferRateLimitingExtensions
            .SensitiveOperationPolicy)]
    public async Task<IActionResult> Create(
        Guid workspaceId,
        CreateWorkspaceOwnershipTransferDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var actor = await actors.ResolveAsync(HttpContext);

        if (actor is null)
        {
            return Unauthorized();
        }

        var result = await issuance.IssueAsync(
            workspaceId,
            actor.UserId,
            request.RecipientUserId,
            request.Password,
            actor.SessionId,
            ct);

        if (result.PasswordStatus !=
            WorkspaceOwnershipTransferPasswordStatus.Verified)
        {
            return WorkspaceOwnershipTransferHttpResults
                .PasswordFailure(result.PasswordStatus);
        }

        return result.Issuance?.Status switch
        {
            WorkspaceOwnershipTransferIssuanceStatus.Created =>
                StatusCode(StatusCodes.Status201Created, new
                {
                    id = result.Issuance.TransferId,
                    expiresAt = result.Issuance.ExpiresAt
                }),

            WorkspaceOwnershipTransferIssuanceStatus.InvalidRequest =>
                BadRequest(new { message = "Invalid request." }),

            WorkspaceOwnershipTransferIssuanceStatus.PendingTransferExists =>
                Conflict(new
                {
                    message = "A pending ownership transfer already exists."
                }),

            WorkspaceOwnershipTransferIssuanceStatus.Conflict =>
                WorkspaceOwnershipTransferHttpResults.Conflict(),

            _ => StatusCode(StatusCodes.Status403Forbidden)
        };
    }
}
