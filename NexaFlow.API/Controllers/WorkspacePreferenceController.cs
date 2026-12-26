using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/preference")]
public sealed class WorkspacePreferenceController(
    UserManager<ApplicationUser> userManager,
    AppDbContext db) : ControllerBase
{
    [HttpPut("{workspaceId:guid}")]
    public async Task<IActionResult> Save(
        Guid workspaceId,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        if (workspaceId == Guid.Empty)
        {
            return BadRequest();
        }

        var saved = await new WorkspacePreferenceService(db)
            .SaveAsync(user.Id, workspaceId, ct);

        return saved ? NoContent() : Forbid();
    }
}