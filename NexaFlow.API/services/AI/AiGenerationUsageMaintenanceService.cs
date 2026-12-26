using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.AI;

public sealed class AiGenerationUsageMaintenanceService(
    AppDbContext db,
    TimeProvider clock)
{
    public async Task<int> RecoverAsync(
        CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var cutoff = now.AddMinutes(-15);

        var ids = await db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .Where(item =>
                item.Status == "Reserved" &&
                item.StartedAt <= cutoff)
            .OrderBy(item => item.StartedAt)
            .ThenBy(item => item.Id)
            .Select(item => item.Id)
            .Take(500)
            .ToListAsync(ct);

        return await db.Set<AiGenerationUsage>()
            .Where(item =>
                ids.Contains(item.Id) &&
                item.Status == "Reserved" &&
                item.StartedAt <= cutoff)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.Status, "Failed")
                .SetProperty(item => item.CompletedAt, now),
                ct);
    }

    public async Task<int> PurgeAsync(
        CancellationToken ct = default)
    {
        var cutoff = clock.GetUtcNow()
            .UtcDateTime.Date.AddDays(-90);

        var ids = await db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .Where(item =>
                item.Status != "Reserved" &&
                item.CompletedAt != null &&
                item.CompletedAt < cutoff)
            .OrderBy(item => item.CompletedAt)
            .ThenBy(item => item.Id)
            .Select(item => item.Id)
            .Take(500)
            .ToListAsync(ct);

        return await db.Set<AiGenerationUsage>()
            .Where(item =>
                ids.Contains(item.Id) &&
                item.Status != "Reserved" &&
                item.CompletedAt != null &&
                item.CompletedAt < cutoff)
            .ExecuteDeleteAsync(ct);
    }
}
