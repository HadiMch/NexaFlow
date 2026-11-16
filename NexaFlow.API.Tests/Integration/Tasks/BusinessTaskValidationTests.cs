
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Tasks;

namespace NexaFlow.API.Tests.Integration.Tasks;

public class BusinessTaskValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task CreateTask_WhitespaceTitle_ReturnsBadRequest(
        string title)
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        var dto = new CreateBusinessTaskDto
        {
            Title = title,
            Priority = "Medium",
            Status = "To Do"
        };

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/businesstasks", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTask_InvalidPriority_ReturnsBadRequest()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        var dto = new CreateBusinessTaskDto
        {
            Title = "Test Task",
            Priority = "Critical",
            Status = "To Do"
        };

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/businesstasks", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTask_InvalidStatus_ReturnsBadRequest()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        var dto = new CreateBusinessTaskDto
        {
            Title = "Test Task",
            Priority = "High",
            Status = "Finished"
        };

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/businesstasks", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_InvalidTitle_ReturnsBadRequest()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        var created = await fixture.CreateTaskAsync();

        var dto = new UpdateBusinessTaskDto
        {
            Title = "   ",
            Priority = "Medium",
            Status = "To Do"
        };

        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/businesstasks/{created.Id}", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var unchanged = await fixture.Client
            .GetFromJsonAsync<BusinessTaskResponseDto>(
                $"/api/businesstasks/{created.Id}");

        Assert.NotNull(unchanged);
        Assert.Equal(created.Title, unchanged.Title);
    }
}
