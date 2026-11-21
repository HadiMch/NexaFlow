
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Products;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(
    ProductReadService reads,
    ProductWriteService writes,
    WorkspaceRequestContext workspace) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Product>>> GetProducts(
        CancellationToken ct)
    {
        var id = await workspace.GetRequiredWorkspaceIdAsync(ct);
        return Ok(await reads.GetAllAsync(id, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetProductById(
        int id, CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);
        var product = await reads.GetByIdAsync(workspaceId, id, ct);

        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<Product>> CreateProduct(
        [FromBody] CreateProductDto dto, CancellationToken ct)
    {
        var id = await workspace.GetRequiredWorkspaceIdAsync(ct);
        var product = await writes.CreateAsync(id, dto, ct);

        return CreatedAtAction(
            nameof(GetProductById),
            new { id = product.Id },
            product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProduct(
        int id, [FromBody] UpdateProductDto dto, CancellationToken ct)
    {
        var workspaceId = await workspace.GetRequiredWorkspaceIdAsync(ct);

        return await writes.UpdateAsync(workspaceId, id, dto, ct)
            ? NoContent()
            : NotFound();
    }


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProduct(
        int id,
        CancellationToken ct)
    {
        // Only workspace Admins and Owners may delete products.
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(
                WorkspaceRole.Admin,
                ct);

        return await writes.DeleteAsync(workspaceId, id, ct)
            ? NoContent()
            : NotFound();
    }


    [HttpGet("stats")]
    public async Task<ActionResult<InventoryStatsDto>> GetInventoryStats(
        CancellationToken ct)
    {
        var id = await workspace.GetRequiredWorkspaceIdAsync(ct);
        return Ok(await reads.GetStatsAsync(id, ct));
    }
}
