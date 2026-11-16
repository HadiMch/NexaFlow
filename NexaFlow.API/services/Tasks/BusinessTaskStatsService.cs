
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Tasks;

namespace NexaFlow.API.Services.Tasks;

public sealed class BusinessTaskStatsService(AppDbContext db)
{
    public async Task<BusinessTaskStatsDto> GetStatsAsync(
        Guid workspaceId,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var tasks = db.BusinessTasks
            .AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId);

        return new BusinessTaskStatsDto
        {
            TotalTasks = await tasks.CountAsync(ct),

            TodoTasks = await tasks.CountAsync(
                t => t.Status == "To Do", ct),

            InProgressTasks = await tasks.CountAsync(
                t => t.Status == "In Progress", ct),

            CompletedTasks = await tasks.CountAsync(
                t => t.Status == "Completed", ct),

            OverdueTasks = await tasks.CountAsync(
                t => t.DueDate != null &&
                     t.DueDate < now &&
                     t.Status != "Completed", ct)
        };
    }
}
