
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Mappers;

namespace NexaFlow.API.Services.Tasks;

public sealed class BusinessTaskReadService(AppDbContext db)
{
    public async Task<List<BusinessTaskResponseDto>> GetAllAsync(
        Guid workspaceId,
        CancellationToken ct = default)
    {
        var tasks = await db.BusinessTasks
            .AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return tasks
            .Select(BusinessTaskMapper.ToResponseDto)
            .ToList();
    }

    public async Task<BusinessTaskResponseDto?> GetByIdAsync(
        Guid workspaceId,
        int id,
        CancellationToken ct = default)
    {
        var task = await db.BusinessTasks
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.Id == id && t.WorkspaceId == workspaceId,
                ct);

        return task is null
            ? null
            : BusinessTaskMapper.ToResponseDto(task);
    }
}
