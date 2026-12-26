using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize(Policy = SystemRoles.AdministratorPolicy)]
[Route("api/admin/workspaces")]
public sealed class AdminWorkspaceLifecycleController(
    WorkspacePurgeService purgeService)
    : ControllerBase
{
    [HttpPost("{workspaceId:guid}/purge")]
    public async Task<IActionResult> Purge(
        Guid workspaceId,
        [FromBody] WorkspacePurgeRequestDto request,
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

        var administratorId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(administratorId))
        {
            return Unauthorized();
        }

        var result = await purgeService.PurgeAsync(
            workspaceId,
            administratorId,
            request.Reason,
            ct);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}