
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Products;

public sealed class ProductWriteService(AppDbContext db)
{
    public Task<Product> CreateAsync(
        Guid workspaceId, CreateProductDto dto, CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => CreateCoreAsync(workspaceId, dto, ct),
                ct);
    }

    private async Task<Product> CreateCoreAsync(
        Guid workspaceId, CreateProductDto dto, CancellationToken ct)
    {
        var product = new Product
        {
            WorkspaceId = workspaceId,
            Name = dto.Name,
            SKU = dto.SKU,
            Quantity = dto.Quantity,
            Price = dto.Price,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        return product;
    }

    public Task<bool> UpdateAsync(
        Guid workspaceId, int id, UpdateProductDto dto,
        CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => UpdateCoreAsync(workspaceId, id, dto, ct),
                ct);
    }

    private async Task<bool> UpdateCoreAsync(
        Guid workspaceId, int id, UpdateProductDto dto,
        CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(
            p => p.Id == id && p.WorkspaceId == workspaceId, ct);

        if (product is null)
            return false;

        product.Name = dto.Name;
        product.SKU = dto.SKU;
        product.Quantity = dto.Quantity;
        product.Price = dto.Price;

        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> DeleteAsync(
        Guid workspaceId, int id, CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => DeleteCoreAsync(workspaceId, id, ct),
                ct);
    }

    private async Task<bool> DeleteCoreAsync(
        Guid workspaceId, int id, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(
            p => p.Id == id && p.WorkspaceId == workspaceId, ct);

        if (product is null)
            return false;

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
