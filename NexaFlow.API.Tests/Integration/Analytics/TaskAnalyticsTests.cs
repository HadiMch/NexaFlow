
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Tasks;

namespace NexaFlow.API.Tests.Integration.Analytics;

public class TaskAnalyticsTests
{
    [Fact]
    public async Task Overview_OverdueTask_IsCounted()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        var before = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(before);

        var task = new BusinessTask
        {
            Title = "Overdue analytics regression test",
            Priority = "High",
            Status = "To Do",
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(-2)
        };

        await fixture.InsertTaskAsync(task);

        var after = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(after);

        Assert.Equal(before.TotalTasks + 1, after.TotalTasks);
        Assert.Equal(before.OverdueTasks + 1, after.OverdueTasks);
        Assert.Equal(before.PendingTasks + 1, after.PendingTasks);
        Assert.Equal(before.TodoTasks + 1, after.TodoTasks);
    }

    [Fact]
    public async Task TaskTrends_CompletedTask_IsCounted()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        // Use yesterday to avoid the UTC midnight boundary.
        var testDate = DateTime.UtcNow.Date.AddDays(-1);
        var timestamp = testDate.AddHours(12);
        var dateKey = testDate.ToString("yyyy-MM-dd");

        var before = await fixture.Client
            .GetFromJsonAsync<List<TaskTrendDto>>(
                "/api/analytics/task-trends?days=7");

        Assert.NotNull(before);

        var beforeDay = Assert.Single(
            before,
            t => t.Date == dateKey);

        var task = new BusinessTask
        {
            Title = "Completed analytics regression test",
            Priority = "Medium",
            Status = "Completed",
            CreatedAt = timestamp,
            CompletedAt = timestamp
        };

        await fixture.InsertTaskAsync(task);

        var after = await fixture.Client
            .GetFromJsonAsync<List<TaskTrendDto>>(
                "/api/analytics/task-trends?days=7");

        Assert.NotNull(after);

        var afterDay = Assert.Single(
            after,
            t => t.Date == dateKey);

        Assert.Equal(
            beforeDay.CreatedTasks + 1,
            afterDay.CreatedTasks);

        Assert.Equal(
            beforeDay.CompletedTasks + 1,
            afterDay.CompletedTasks);
    }

    [Fact]
    public async Task TaskStats_ReturnsValidStatistics()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/businesstasks/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var stats = await response.Content
            .ReadFromJsonAsync<BusinessTaskStatsDto>();

        Assert.NotNull(stats);

        Assert.True(stats.TotalTasks >= 0);
        Assert.True(stats.OverdueTasks >= 0);
        Assert.True(stats.CompletedTasks >= 0);

        Assert.Equal(0, stats.TotalTasks);
        Assert.Equal(0, stats.CompletedTasks);
        Assert.Equal(0, stats.OverdueTasks);
    }
}
