
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Tasks;

public class TaskWorkspaceIsolationTests
{
    [Fact]
    public async Task Member_CanCreateAndReadOwnTask()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        var task = await owner.CreateTaskAsync();

        var result = await owner.Client
            .GetFromJsonAsync<BusinessTaskResponseDto>(
                $"/api/businesstasks/{task.Id}");

        Assert.NotNull(result);
        Assert.Equal(task.Id, result.Id);
        Assert.Equal(task.Title, result.Title);
    }

    [Fact]
    public async Task OtherWorkspace_CannotReadTask()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        var task = await owner.CreateTaskAsync();

        using var response = await outsider.Client.GetAsync(
            $"/api/businesstasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OtherWorkspace_CannotDeleteTask()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync( WorkspaceRole.Admin);

        var task = await owner.CreateTaskAsync();

        using var response = await outsider.Client.DeleteAsync(
            $"/api/businesstasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var check = await owner.Client.GetAsync(
            $"/api/businesstasks/{task.Id}");

        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
    }

    [Fact]
    public async Task OtherWorkspace_CannotModifyTask()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        var task = await owner.CreateTaskAsync();

        var update = new UpdateBusinessTaskDto
        {
            Title = "Unauthorized Modification",
            Description = "Should never be saved",
            Priority = "Low",
            Status = "Completed"
        };

        using var response = await outsider.Client.PutAsJsonAsync(
            $"/api/businesstasks/{task.Id}",
            update);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchanged = await owner.Client
            .GetFromJsonAsync<BusinessTaskResponseDto>(
                $"/api/businesstasks/{task.Id}");

        Assert.NotNull(unchanged);
        Assert.Equal(task.Title, unchanged.Title);
        Assert.Equal("To Do", unchanged.Status);
        Assert.Null(unchanged.CompletedAt);
    }

    [Fact]
    public async Task OtherWorkspace_CannotDiscoverTask()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        var task = await owner.CreateTaskAsync();

        var outsiderTasks = await outsider.Client
            .GetFromJsonAsync<List<BusinessTaskResponseDto>>(
                "/api/businesstasks");

        Assert.NotNull(outsiderTasks);
        Assert.DoesNotContain(outsiderTasks, t => t.Id == task.Id);
    }

    [Fact]
    public async Task TaskStatistics_AreWorkspaceScoped()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        await owner.CreateTaskAsync();

        var ownerStats = await owner.Client
            .GetFromJsonAsync<BusinessTaskStatsDto>(
                "/api/businesstasks/stats");

        var outsiderStats = await outsider.Client
            .GetFromJsonAsync<BusinessTaskStatsDto>(
                "/api/businesstasks/stats");

        Assert.NotNull(ownerStats);
        Assert.NotNull(outsiderStats);

        Assert.Equal(1, ownerStats.TotalTasks);
        Assert.Equal(1, ownerStats.TodoTasks);
        Assert.Equal(0, ownerStats.CompletedTasks);

        Assert.Equal(0, outsiderStats.TotalTasks);
        Assert.Equal(0, outsiderStats.TodoTasks);
        Assert.Equal(0, outsiderStats.CompletedTasks);
        Assert.Equal(0, outsiderStats.OverdueTasks);
    }
}
