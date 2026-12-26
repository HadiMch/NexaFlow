using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.CustomerActivities;

public sealed class CustomerActivityWriteService(AppDbContext db)
{
    public Task<CustomerActivityResponseDto?> CreateAsync(
        Guid workspaceId,
        CreateCustomerActivityDto dto,
        CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => CreateCoreAsync(workspaceId, dto, ct),
                ct);
    }

    private async Task<CustomerActivityResponseDto?> CreateCoreAsync(
        Guid workspaceId,
        CreateCustomerActivityDto dto,
        CancellationToken ct)
    {
        var customerExists = await db.Customers
            .AsNoTracking()
            .AnyAsync(
                customer =>
                    customer.Id == dto.CustomerId
                    && customer.WorkspaceId == workspaceId,
                ct);

        if (!customerExists)
            return null;

        var activity = new CustomerActivity
        {
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Description = dto.Description,
            FollowUpDate = dto.FollowUpDate,
            CreatedAt = DateTime.UtcNow
        };

        db.CustomerActivities.Add(activity);

        await db.SaveChangesAsync(ct);

        return new CustomerActivityResponseDto
        {
            Id = activity.Id,
            CustomerId = activity.CustomerId,
            Type = activity.Type,
            Description = activity.Description,
            FollowUpDate = activity.FollowUpDate,
            CreatedAt = activity.CreatedAt
        };
    }

    public Task<bool> UpdateAsync(
        Guid workspaceId,
        int id,
        UpdateCustomerActivityDto dto,
        CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => UpdateCoreAsync(workspaceId, id, dto, ct),
                ct);
    }

    private async Task<bool> UpdateCoreAsync(
        Guid workspaceId,
        int id,
        UpdateCustomerActivityDto dto,
        CancellationToken ct)
    {
        var activity = await db.CustomerActivities
            .FirstOrDefaultAsync(
                item =>
                    item.Id == id
                    && item.Customer.WorkspaceId == workspaceId,
                ct);

        if (activity is null)
            return false;

        activity.Type = dto.Type;
        activity.Description = dto.Description;
        activity.FollowUpDate = dto.FollowUpDate;

        await db.SaveChangesAsync(ct);

        return true;
    }

    public Task<bool> DeleteAsync(
        Guid workspaceId,
        int id,
        CancellationToken ct)
    {
        return new WorkspaceBusinessMutationTransaction(db)
            .ExecuteAsync(
                workspaceId,
                () => DeleteCoreAsync(workspaceId, id, ct),
                ct);
    }

    private async Task<bool> DeleteCoreAsync(
        Guid workspaceId,
        int id,
        CancellationToken ct)
    {
        var activity = await db.CustomerActivities
            .FirstOrDefaultAsync(
                item =>
                    item.Id == id
                    && item.Customer.WorkspaceId == workspaceId,
                ct);

        if (activity is null)
            return false;

        db.CustomerActivities.Remove(activity);

        await db.SaveChangesAsync(ct);

        return true;
    }
}