using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiBusinessInsightsBuilderTests
{
    [Fact]
    public void EmptyWorkspace_DoesNotInventCompletionRate()
    {
        var result = AiBusinessInsightsBuilder.Build(
            new AnalyticsOverviewDto(),
            DateTime.UtcNow);

        Assert.DoesNotContain(
            result.Metrics,
            metric => metric.Key == "completion_rate");

        Assert.All(result.Charts, chart =>
            Assert.All(chart.Points, point =>
                Assert.Equal(0m, point.Value)));
    }

    [Fact]
    public void InventoryChart_UsesActualProductCounts()
    {
        var result = AiBusinessInsightsBuilder.Build(
            new AnalyticsOverviewDto
            {
                TotalProducts = 20,
                LowStockProducts = 7
            },
            DateTime.UtcNow);

        var chart = Assert.Single(
            result.Charts,
            chart => chart.Key == "inventory_status");

        Assert.Equal(7m, chart.Points[0].Value);
        Assert.Equal(13m, chart.Points[1].Value);
    }

    [Fact]
    public void PendingTaskChart_DoesNotDoubleCountOverdueTasks()
    {
        var result = AiBusinessInsightsBuilder.Build(
            new AnalyticsOverviewDto
            {
                PendingTasks = 12,
                OverdueTasks = 4
            },
            DateTime.UtcNow);

        var chart = Assert.Single(
            result.Charts,
            chart => chart.Key == "pending_tasks");

        Assert.Equal(12m,
            chart.Points.Sum(point => point.Value));
    }

    [Fact]
    public void Findings_IdentifyRecordedOperationalConcerns()
    {
        var result = AiBusinessInsightsBuilder.Build(
            new AnalyticsOverviewDto
            {
                TotalProducts = 10,
                LowStockProducts = 3,
                PendingTasks = 8,
                OverdueTasks = 2
            },
            DateTime.UtcNow);

        Assert.Contains(result.Findings,
            finding => finding.Contains("2 tasks are overdue"));

        Assert.Contains(result.Findings,
            finding => finding.Contains("3 products"));
    }

    [Fact]
    public void InventoryValue_IsNotPresentedAsProfit()
    {
        var result = AiBusinessInsightsBuilder.Build(
            new AnalyticsOverviewDto
            {
                TotalInventoryValue = 12500m
            },
            DateTime.UtcNow);

        var metric = Assert.Single(
            result.Metrics,
            metric => metric.Key == "inventory_value");

        Assert.Equal(12500m, metric.Value);

        Assert.Contains(result.Limitations,
            value => value.Contains("does not represent revenue or profit"));
    }
}
