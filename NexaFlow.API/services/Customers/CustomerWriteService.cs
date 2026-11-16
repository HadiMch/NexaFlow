
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Customers;

public sealed class CustomerWriteService(AppDbContext db){
    public async Task<Customer> CreateAsync(Guid workspaceId,CreateCustomerDto dto,CancellationToken ct){
        var customer = new Customer{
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

    public async Task<bool> UpdateAsync(Guid workspaceId,int id,UpdateCustomerDto dto,CancellationToken ct){
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId, ct);

        if (customer is null)
            return false;

        customer.Name = dto.Name;
        customer.Email = dto.Email;
        customer.Phone = dto.Phone;

        await db.SaveChangesAsync(ct);

        return true;
    }

    public async Task<bool> DeleteAsync(Guid workspaceId, int id, CancellationToken ct){
        var customer = await db.Customers.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId, ct);

        if (customer is null)
            return false;

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(ct);
        return true;
    }
}