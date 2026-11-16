
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Services;

public sealed class AnalyticsService(
    AppDbContext db,
    WorkspaceRequestContext workspace)
{
    public async Task<AnalyticsOverviewDto> GetOverviewAsync(
        CancellationToken ct = default)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        var now = DateTime.UtcNow;

        var customers = db.Customers
            .AsNoTracking()
            .Where(c => c.WorkspaceId == workspaceId);

        var products = db.Products
            .AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId);

        var tasks = db.BusinessTasks
            .AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId);

        var totalTasks = await tasks.CountAsync(ct);

        var completedTasks = await tasks.CountAsync(
            t => t.Status == "Completed", ct);

        var completionRate = totalTasks == 0
            ? 0m
            : Math.Round(
                (decimal)completedTasks / totalTasks * 100m,
                2);

        return new AnalyticsOverviewDto
        {
            TotalCustomers = await customers.CountAsync(ct),

            TotalProducts = await products.CountAsync(ct),

            TotalStockQuantity = await products
                .SumAsync(p => (long)p.Quantity, ct),

            TotalInventoryValue = await products
                .SumAsync(p => p.Price * p.Quantity, ct),

            LowStockProducts = await products.CountAsync(
                p => p.Quantity <= 5, ct),

            TotalTasks = totalTasks,

            TodoTasks = await tasks.CountAsync(
                t => t.Status == "To Do", ct),

            InProgressTasks = await tasks.CountAsync(
                t => t.Status == "In Progress", ct),

            CompletedTasks = completedTasks,

            PendingTasks = await tasks.CountAsync(
                t => t.Status != "Completed", ct),

            OverdueTasks = await tasks.CountAsync(
                t => t.DueDate != null &&
                     t.DueDate < now &&
                     t.Status != "Completed", ct),

            TaskCompletionRate = completionRate
        };
    }
}
