using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/incoming-requests")]
public sealed class WorkspaceIncomingRequestsController(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    TimeProvider timeProvider)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var requests = await new WorkspaceIncomingRequestsService(
            db, timeProvider).ListAsync(user.Id, ct);

        return Ok(requests);
    }
}