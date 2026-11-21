
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Services.Tasks;
using NexaFlow.API.Models;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BusinessTasksController(
    BusinessTaskReadService reads,
    BusinessTaskWriteService writes,
    BusinessTaskStatsService stats,
    WorkspaceRequestContext workspace) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<BusinessTaskResponseDto>>> GetAll(
        CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);
        return Ok(await reads.GetAllAsync(workspaceId, ct));
    }

    [HttpGet("stats")]
    public async Task<ActionResult<BusinessTaskStatsDto>> GetStats(
        CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);
        return Ok(await stats.GetStatsAsync(workspaceId, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BusinessTaskResponseDto>> GetById(
        int id,
        CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);
        var task = await reads.GetByIdAsync(workspaceId, id, ct);

        return task is null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<BusinessTaskResponseDto>> Create(
        [FromBody] CreateBusinessTaskDto dto,
        CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);

        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest("Task title cannot be empty.");

        var task = await writes.CreateAsync(workspaceId, dto, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = task.Id },
            task);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateBusinessTaskDto dto,
        CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);

        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest("Task title cannot be empty.");

        return await writes.UpdateAsync(workspaceId, id, dto, ct)
            ? NoContent()
            : NotFound();
    }


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        // Only workspace Admins and Owners may delete tasks.
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(
                WorkspaceRole.Admin,
                ct);

        return await writes.DeleteAsync(workspaceId, id, ct)
            ? NoContent()
            : NotFound();
    }
}
