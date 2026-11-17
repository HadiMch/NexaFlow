using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.CustomerActivities;

public sealed class CustomerActivityReadService(AppDbContext db)
{
    private IQueryable<CustomerActivity> ForWorkspace(Guid workspaceId)
    {
        return db.CustomerActivities
            .AsNoTracking()
            .Where(activity =>
                activity.Customer.WorkspaceId == workspaceId);
    }

    private static IQueryable<CustomerActivityResponseDto> ToResponses(
        IQueryable<CustomerActivity> query)
    {
        return query.Select(activity => new CustomerActivityResponseDto
        {
            Id = activity.Id,
            CustomerId = activity.CustomerId,
            Type = activity.Type,
            Description = activity.Description,
            FollowUpDate = activity.FollowUpDate,
            CreatedAt = activity.CreatedAt
        });
    }

    public Task<List<CustomerActivityResponseDto>> GetAllAsync(
        Guid workspaceId,
        int customerId,
        CancellationToken ct)
    {
        return ToResponses(
                ForWorkspace(workspaceId)
                    .Where(activity => activity.CustomerId == customerId)
                    .OrderByDescending(activity => activity.CreatedAt)
                    .ThenByDescending(activity => activity.Id))
            .ToListAsync(ct);
    }

    public Task<CustomerActivityResponseDto?> GetByIdAsync(
        Guid workspaceId,
        int id,
        CancellationToken ct)
    {
        return ToResponses(
                ForWorkspace(workspaceId)
                    .Where(activity => activity.Id == id))
            .FirstOrDefaultAsync(ct);
    }
}