
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Customers;

public sealed class CustomerWriteService(AppDbContext db)
{
    public Task<Customer> CreateAsync(Guid workspaceId, CreateCustomerDto dto, CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => CreateCoreAsync(workspaceId, dto, ct),
                ct);
    }

    private async Task<Customer> CreateCoreAsync(Guid workspaceId, CreateCustomerDto dto, CancellationToken ct)
    {
        var customer = new Customer
        {
            WorkspaceId = workspaceId,
            Name = dto.Name,
            Email = dto.Email,
            Phone = dto.Phone,
            CreatedAt = DateTime.UtcNow
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer;
    }

    public Task<bool> UpdateAsync(Guid workspaceId, int id, UpdateCustomerDto dto, CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => UpdateCoreAsync(workspaceId, id, dto, ct),
                ct);
    }

    private async Task<bool> UpdateCoreAsync(Guid workspaceId, int id, UpdateCustomerDto dto, CancellationToken ct)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId, ct);

        if (customer is null)
            return false;

        customer.Name = dto.Name;
        customer.Email = dto.Email;
        customer.Phone = dto.Phone;

        await db.SaveChangesAsync(ct);

        return true;
    }

    public Task<bool> DeleteAsync(Guid workspaceId, int id, CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => DeleteCoreAsync(workspaceId, id, ct),
                ct);
    }

    private async Task<bool> DeleteCoreAsync(Guid workspaceId, int id, CancellationToken ct)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId, ct);

        if (customer is null)
            return false;

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(ct);
        return true;
    }
}