
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Customers;

public sealed class CustomerReadService(AppDbContext db){
    private IQueryable<Customer> ForWorkspace(Guid workspaceId) =>
        db.Customers.AsNoTracking().Where(customer => customer.WorkspaceId == workspaceId);

    public Task<Customer?> GetByIdAsync(
        Guid workspaceId, int id, CancellationToken ct) =>
        ForWorkspace(workspaceId).FirstOrDefaultAsync(customer => customer.Id == id, ct);

    public Task<int> CountAsync(Guid workspaceId, CancellationToken ct) =>
        ForWorkspace(workspaceId).CountAsync(ct);

    public Task<List<Customer>> SearchAsync(Guid workspaceId, string name, CancellationToken ct){
        var term = name.Trim();
        return ForWorkspace(workspaceId).Where(customer =>EF.Functions.ILike(customer.Name, $"%{term}%")).ToListAsync(ct);
    }

    public async Task<PagedResultDto<Customer>> GetPageAsync(
        Guid workspaceId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = ForWorkspace(workspaceId);

        if (!string.IsNullOrWhiteSpace(search)){
            var term = search.Trim();

            query = query.Where(customer => EF.Functions.ILike(customer.Name, $"%{term}%"));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(customer => customer.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResultDto<Customer>{
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }
}