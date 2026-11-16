
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Mappers;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Tasks;

public sealed class BusinessTaskWriteService(AppDbContext db)
{
    public async Task<BusinessTaskResponseDto> CreateAsync(
        Guid workspaceId,
        CreateBusinessTaskDto dto,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var task = new BusinessTask
        {
            WorkspaceId = workspaceId,
            Title = dto.Title.Trim(),
            Description = dto.Description,
            Priority = dto.Priority,
            Status = dto.Status,
            DueDate = dto.DueDate,
            CreatedAt = now,
            CompletedAt = dto.Status == "Completed" ? now : null
        };

        db.BusinessTasks.Add(task);
        await db.SaveChangesAsync(ct);

        return BusinessTaskMapper.ToResponseDto(task);
    }

    public async Task<bool> UpdateAsync(
        Guid workspaceId,
        int id,
        UpdateBusinessTaskDto dto,
        CancellationToken ct = default)
    {
        var task = await db.BusinessTasks.FirstOrDefaultAsync(
            t => t.Id == id && t.WorkspaceId == workspaceId,
            ct);

        if (task is null)
            return false;

        task.Title = dto.Title.Trim();
        task.Description = dto.Description;
        task.Priority = dto.Priority;
        task.Status = dto.Status;
        task.DueDate = dto.DueDate;

        if (dto.Status == "Completed")
            task.CompletedAt ??= DateTime.UtcNow;
        else
            task.CompletedAt = null;

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(
        Guid workspaceId,
        int id,
        CancellationToken ct = default)
    {
        var task = await db.BusinessTasks.FirstOrDefaultAsync(
            t => t.Id == id && t.WorkspaceId == workspaceId,
            ct);

        if (task is null)
            return false;

        db.BusinessTasks.Remove(task);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
