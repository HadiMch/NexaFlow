using NexaFlow.API.DTOs.AI;
using NexaFlow.API.DTOs.Analytics;

namespace NexaFlow.API.Services.AI;

internal static class AiBusinessInsightsBuilder
{
    internal static AiBusinessInsightsDto Build(
        AnalyticsOverviewDto data,
        DateTime generatedAt)
    {
        var metrics = new List<AiBusinessMetricDto>
        {
            new("customers", "Customers",
                data.TotalCustomers, "count"),

            new("products", "Products",
                data.TotalProducts, "count"),

            new("stock", "Stock quantity",
                data.TotalStockQuantity, "units"),

            new("inventory_value", "Inventory value",
                data.TotalInventoryValue, "workspace_currency"),

            new("low_stock", "Low-stock products",
                data.LowStockProducts, "count"),

            new("pending_tasks", "Pending tasks",
                data.PendingTasks, "count"),

            new("overdue_tasks", "Overdue tasks",
                data.OverdueTasks, "count")
        };

        if (data.TotalTasks > 0)
        {
            metrics.Add(new(
                "completion_rate",
                "Task completion",
                data.TaskCompletionRate,
                "percent"));
        }

        var charts = new List<AiBusinessChartDto>
        {
            new(
                "task_status",
                "Task distribution",
                "count",
                [
                    new("To do", data.TodoTasks),
                    new("In progress", data.InProgressTasks),
                    new("Completed", data.CompletedTasks)
                ]),

            new(
                "inventory_status",
                "Inventory availability",
                "count",
                [
                    new("Low stock", data.LowStockProducts),
                    new("Above low-stock threshold",
                        data.TotalProducts -
                        data.LowStockProducts)
                ]),

            new(
                "pending_tasks",
                "Pending task breakdown",
                "count",
                [
                    new("Overdue", data.OverdueTasks),
                    new("Other pending",
                        data.PendingTasks -
                        data.OverdueTasks)
                ])
        };

        var findings = new List<string>();

        if (data.OverdueTasks > 0)
        {
            findings.Add(
                $"{data.OverdueTasks} tasks are overdue. " +
                "Review deadlines and prioritize unresolved work.");
        }

        if (data.LowStockProducts > 0)
        {
            findings.Add(
                $"{data.LowStockProducts} products have five or fewer units. " +
                "Review replenishment requirements.");
        }

        if (data.TotalCustomers == 0)
        {
            findings.Add(
                "No customers are currently recorded in this workspace.");
        }

        if (data.TotalTasks == 0)
        {
            findings.Add(
                "No tasks are recorded. A task completion rate " +
                "cannot be meaningfully calculated.");
        }

        if (data.TotalProducts == 0)
        {
            findings.Add(
                "No products are currently recorded.");
        }

        if (findings.Count == 0)
        {
            findings.Add(
                "The available snapshot contains no overdue tasks " +
                "or low-stock products. Continue monitoring operations.");
        }

        return new AiBusinessInsightsDto(
            generatedAt,
            "NexaFlow workspace analytics",
            metrics,
            charts,
            findings,
            [
                "Figures represent current workspace observations.",
                "Low stock means a quantity of five units or fewer.",
                "Inventory value is recorded price multiplied by quantity.",
                "Inventory value does not represent revenue or profit.",
                "Historical trends cannot be established from this snapshot.",
                "Customer counts do not establish engagement or satisfaction."
            ]);
    }
}
