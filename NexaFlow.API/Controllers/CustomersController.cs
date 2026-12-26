
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController(
    CustomerReadService reads,
    CustomerWriteService writes,
    WorkspaceRequestContext workspace) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerResponseDto>> GetCustomerById(
        int id, CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        var customer = await reads.GetByIdAsync(workspaceId, id, ct);

        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<CustomerResponseDto>>> GetCustomers(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest("Invalid pagination parameters.");

        return Ok(
            await reads.GetPageAsync(
                workspaceId, search, page, pageSize, ct));
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<CustomerResponseDto>>> SearchCustomers(
        [FromQuery] string name,
        CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest("Please enter a name.");

        return Ok(await reads.SearchAsync(workspaceId, name, ct));
    }

    [HttpGet("count")]
    public async Task<ActionResult<int>> GetCustomerCount(
        CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        return Ok(await reads.CountAsync(workspaceId, ct));
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponseDto>> CreateCustomer(
        [FromBody] CreateCustomerDto dto,
        CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        var customer = await writes.CreateAsync(workspaceId, dto, ct);

        return CreatedAtAction(
            nameof(GetCustomerById),
            new { id = customer.Id },
            new CustomerResponseDto
            {
                Id = customer.Id,
                WorkspaceId = customer.WorkspaceId,
                Name = customer.Name,
                Email = customer.Email,
                Phone = customer.Phone,
                CreatedAt = customer.CreatedAt,
                ActivityCount = 0
            });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCustomer(
        int id,
        [FromBody] UpdateCustomerDto dto,
        CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        return await writes.UpdateAsync(workspaceId, id, dto, ct)
            ? NoContent()
            : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCustomer(
        int id,
        CancellationToken ct)
    {
        // Only workspace Admins and Owners may delete customers.
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(
                WorkspaceRole.Admin,
                ct);

        return await writes.DeleteAsync(workspaceId, id, ct)
            ? NoContent()
            : NotFound();
    }
}
