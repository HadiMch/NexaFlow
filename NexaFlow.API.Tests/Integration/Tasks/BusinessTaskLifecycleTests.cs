
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Tasks;

public class BusinessTaskLifecycleTests
{
    [Fact]
    public async Task CreateTask_ValidRequest_ReturnsCreated()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync();

        var dto = new CreateBusinessTaskDto
        {
            Title = "Integration test task",
            Description = "Testing task creation",
            Priority = "High",
            Status = "To Do"
        };

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/businesstasks", dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content
            .ReadFromJsonAsync<BusinessTaskResponseDto>();

        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(dto.Title, created.Title);
        Assert.Equal(dto.Priority, created.Priority);
        Assert.Equal(dto.Status, created.Status);
        Assert.Null(created.CompletedAt);

        using var readResponse = await fixture.Client.GetAsync(
            $"/api/businesstasks/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_ToCompleted_SetsCompletedAt()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync();

        var created = await fixture.CreateTaskAsync();

        var dto = new UpdateBusinessTaskDto
        {
            Title = created.Title,
            Description = created.Description,
            Priority = created.Priority,
            Status = "Completed",
            DueDate = created.DueDate
        };

        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/businesstasks/{created.Id}", dto);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await fixture.Client
            .GetFromJsonAsync<BusinessTaskResponseDto>(
                $"/api/businesstasks/{created.Id}");

        Assert.NotNull(updated);
        Assert.Equal("Completed", updated.Status);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public async Task Member_CannotDeleteOwnTask()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync(
                WorkspaceRole.Member);

        var created = await fixture.CreateTaskAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/businesstasks/{created.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/businesstasks/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Owner)]
    public async Task PrivilegedUser_CanDeleteOwnTask(
        WorkspaceRole role)
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync(role);

        var created = await fixture.CreateTaskAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/businesstasks/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/businesstasks/{created.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteNonExistingTask_ReturnsNotFound()
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        using var response = await fixture.Client.DeleteAsync(
            "/api/businesstasks/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
