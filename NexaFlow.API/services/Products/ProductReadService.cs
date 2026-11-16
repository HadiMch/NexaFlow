
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Products;

public sealed class ProductReadService(AppDbContext db)
{
    private IQueryable<Product> ForWorkspace(Guid workspaceId) =>
        db.Products.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId);

    public Task<List<Product>> GetAllAsync(
        Guid workspaceId, CancellationToken ct) =>
        ForWorkspace(workspaceId)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

    public Task<Product?> GetByIdAsync(
        Guid workspaceId, int id, CancellationToken ct) =>
        ForWorkspace(workspaceId)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<InventoryStatsDto> GetStatsAsync(
        Guid workspaceId, CancellationToken ct)
    {
        var products = ForWorkspace(workspaceId);

        return new InventoryStatsDto
        {
            TotalProducts = await products.CountAsync(ct),
            TotalStockQuantity = await products
                .SumAsync(p => (long)p.Quantity, ct),
            LowStockProducts = await products
                .CountAsync(p => p.Quantity <= 5, ct),
            TotalInventoryValue = await products
                .SumAsync(p => p.Price * p.Quantity, ct)
        };
    }
}
