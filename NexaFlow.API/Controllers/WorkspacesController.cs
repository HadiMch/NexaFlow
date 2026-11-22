
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces")]
public sealed class WorkspacesController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    WorkspaceAccessService workspaceAccess)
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



    [HttpPatch("{workspaceId:guid}")]
    public async Task<ActionResult<WorkspaceResponseDto>> Update(
        Guid workspaceId,
        [FromBody] UpdateWorkspaceRequestDto request,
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

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        // The route ID is authoritative, not X-Workspace-Id.
        var authorized = await workspaceAccess.HasAccessAsync(
            User,
            workspaceId,
            WorkspaceRole.Admin,
            ct);

        if (!authorized)
        {
            return Forbid();
        }

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
        {
            return BadRequest(new
            {
                message = "Workspace name must contain 1–120 characters."
            });
        }

        // Recheck current authorization in the UPDATE statement.
        // A membership revoked before this statement executes
        // cannot authorize the rename.
        var updated = await db.Workspaces
            .Where(w => w.Id == workspaceId)
            .Where(w => db.WorkspaceMemberships.Any(m =>
                m.WorkspaceId == w.Id &&
                m.UserId == user.Id &&
                m.User.IsActive &&
                (m.Role == WorkspaceRole.Admin ||
                m.Role == WorkspaceRole.Owner)))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    w => w.Name, name),
                ct);

        if (updated == 0)
        {
            // Do not disclose workspace existence to unauthorized users.
            return Forbid();
        }

        var response = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspaceId &&
                m.UserId == user.Id)
            .Select(m => new WorkspaceResponseDto
            {
                Id = m.WorkspaceId,
                Name = m.Workspace.Name,
                Role = m.Role.ToString(),
                CreatedAt = m.Workspace.CreatedAt
            })
            .SingleOrDefaultAsync(ct);

        if (response is null)
        {
            return Forbid();
        }

        return Ok(response);
    }


    [HttpGet("{workspaceId:guid}/members")]
    public async Task<ActionResult<
        IReadOnlyList<WorkspaceMemberResponseDto>>> GetMembers(
        Guid workspaceId,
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

        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        // Only Admins and Owners can view member information.
        // Authorization uses the workspace ID from the route.
        var authorized = await workspaceAccess.HasAccessAsync(
            User,
            workspaceId,
            WorkspaceRole.Admin,
            ct);

        if (!authorized)
        {
            return Forbid();
        }

        var members = await db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId)
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.User.Email)
            .Select(m => new
            {
                m.UserId,
                m.User.Email,
                m.Role,
                m.CreatedAt
            })
            .ToListAsync(ct);

        IReadOnlyList<WorkspaceMemberResponseDto> result =
            members.Select(m => new WorkspaceMemberResponseDto
            {
                UserId = m.UserId,
                Email = m.Email ?? string.Empty,
                Role = m.Role.ToString(),
                JoinedAt = m.CreatedAt
            }).ToList();

        return Ok(result);
    }

}
