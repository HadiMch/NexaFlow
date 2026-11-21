using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.CustomerActivities;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Models;


namespace NexaFlow.API.Controllers;

/// <summary>
/// Manages workspace-isolated customer CRM activities.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CustomerActivitiesController(
    CustomerActivityReadService readService,
    CustomerActivityWriteService writeService,
    WorkspaceRequestContext workspaceContext) : ControllerBase
{
    /// <summary>
    /// Retrieves activities for a customer in the selected workspace.
    /// </summary>
    [HttpGet("customer/{customerId:int}")]
    [ProducesResponseType(
        typeof(List<CustomerActivityResponseDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerActivityResponseDto>>> GetByCustomer(
        int customerId,
        CancellationToken ct)
    {
        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(ct);

        var activities = await readService.GetAllAsync(
            workspaceId,
            customerId,
            ct);

        return Ok(activities);
    }

    /// <summary>
    /// Retrieves an activity within the selected workspace.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(
        typeof(CustomerActivityResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerActivityResponseDto>> GetById(
        int id,
        CancellationToken ct)
    {
        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(ct);

        var activity = await readService.GetByIdAsync(
            workspaceId,
            id,
            ct);

        if (activity is null)
            return NotFound();

        return Ok(activity);
    }

    /// <summary>
    /// Creates an activity for a customer in the selected workspace.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(
        typeof(CustomerActivityResponseDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerActivityResponseDto>> Create(
        [FromBody] CreateCustomerActivityDto dto,
        CancellationToken ct)
    {
        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(ct);

        var activity = await writeService.CreateAsync(
            workspaceId,
            dto,
            ct);

        if (activity is null)
            return NotFound();

        return CreatedAtAction(
            nameof(GetById),
            new { id = activity.Id },
            activity);
    }

    /// <summary>
    /// Updates an activity within the selected workspace.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCustomerActivityDto dto,
        CancellationToken ct)
    {
        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(ct);

        var updated = await writeService.UpdateAsync(
            workspaceId,
            id,
            dto,
            ct);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    /// <summary>
    /// Deletes an activity within the selected workspace.
    /// </summary>

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        // Only workspace Admins and Owners may delete CRM activities.
        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(
                WorkspaceRole.Admin,
                ct);

        var deleted = await writeService.DeleteAsync(
            workspaceId,
            id,
            ct);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

}