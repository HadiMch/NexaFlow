
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Services;

public sealed class TaskTrendService(
    AppDbContext db,
    WorkspaceRequestContext workspace)
{
    public async Task<List<TaskTrendDto>> GetTrendsAsync(
        int days,
        CancellationToken ct = default)
    {
        if (days is not (7 or 14 or 30))
            throw new ArgumentOutOfRangeException(nameof(days));

        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        var endDate = DateTime.UtcNow.Date;
        var startDate = endDate.AddDays(-(days - 1));
        var exclusiveEnd = endDate.AddDays(1);

        var tasks = db.BusinessTasks
            .AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId);

        var createdDates = await tasks
            .Where(t =>
                t.CreatedAt >= startDate &&
                t.CreatedAt < exclusiveEnd)
            .Select(t => t.CreatedAt)
            .ToListAsync(ct);

        var completedDates = await tasks
            .Where(t =>
                t.CompletedAt.HasValue &&
                t.CompletedAt.Value >= startDate &&
                t.CompletedAt.Value < exclusiveEnd)
            .Select(t => t.CompletedAt!.Value)
            .ToListAsync(ct);

        var createdCounts = createdDates
            .GroupBy(date => date.Date)
            .ToDictionary(
                group => group.Key,
                group => group.Count());

        var completedCounts = completedDates
            .GroupBy(date => date.Date)
            .ToDictionary(
                group => group.Key,
                group => group.Count());

        var trends = new List<TaskTrendDto>(days);

        for (var i = 0; i < days; i++)
        {
            var date = startDate.AddDays(i);

            trends.Add(new TaskTrendDto
            {
                Date = date.ToString("yyyy-MM-dd"),
                CreatedTasks = createdCounts.GetValueOrDefault(date),
                CompletedTasks = completedCounts.GetValueOrDefault(date)
            });
        }

        return trends;
    }
}
