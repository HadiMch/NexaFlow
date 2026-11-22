
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces")]
public sealed class WorkspacesController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager)
    : ControllerBase
{
    // GET: api/workspaces
    [HttpGet]
    public async Task<ActionResult<
        IReadOnlyList<WorkspaceResponseDto>>> GetAll(
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var memberships = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.UserId == user.Id)
            .Select(m => new
            {
                m.WorkspaceId,
                m.Workspace.Name,
                m.Workspace.CreatedAt,
                m.Role
            })
            .OrderBy(m => m.Name)
            .ThenBy(m => m.WorkspaceId)
            .ToListAsync(ct);

        IReadOnlyList<WorkspaceResponseDto> result =
            memberships
                .Select(m => new WorkspaceResponseDto
                {
                    Id = m.WorkspaceId,
                    Name = m.Name,
                    Role = m.Role.ToString(),
                    CreatedAt = m.CreatedAt
                })
                .ToList();

        return Ok(result);
    }

    // POST: api/workspaces
    [HttpPost]
    public async Task<ActionResult<WorkspaceResponseDto>> Create(
        [FromBody] CreateWorkspaceRequestDto request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new
            {
                message = "Workspace name is required."
            });
        }

        if (name.Length > 120)
        {
            return BadRequest(new
            {
                message =
                    "Workspace name cannot exceed 120 characters."
            });
        }

        var now = DateTime.UtcNow;

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = now
        };

        var membership = new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = user.Id,
            Role = WorkspaceRole.Owner,
            CreatedAt = now
        };

        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(membership);

        // EF Core saves both entries atomically
        // using a relational database transaction.
        await db.SaveChangesAsync(ct);

        var response = new WorkspaceResponseDto
        {
            Id = workspace.Id,
            Name = workspace.Name,
            Role = WorkspaceRole.Owner.ToString(),
            CreatedAt = workspace.CreatedAt
        };

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }
}
