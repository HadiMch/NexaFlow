using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Services.Tasks;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleTaskMutationTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task PendingWorkspace_BlocksTaskMutation(
        string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-task");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var service = new BusinessTaskWriteService(fixture.Db);

        var task = await service.CreateAsync(
            workspace.Id,
            new CreateBusinessTaskDto
            {
                Title = "Original Task",
                Priority = "Medium",
                Status = "To Do"
            });

        await MarkPendingAsync(
            fixture, workspace.Id, owner.Id);

        var error = await Assert.ThrowsAsync<BadHttpRequestException>(
            async () =>
            {
                switch (operation)
                {
                    case "create":
                        await service.CreateAsync(
                            workspace.Id,
                            new CreateBusinessTaskDto
                            {
                                Title = "Blocked Task",
                                Priority = "Medium",
                                Status = "To Do"
                            });
                        break;

                    case "update":
                        await service.UpdateAsync(
                            workspace.Id,
                            task.Id,
                            new UpdateBusinessTaskDto
                            {
                                Title = "Blocked Update",
                                Priority = "High",
                                Status = "Completed"
                            });
                        break;

                    case "delete":
                        await service.DeleteAsync(
                            workspace.Id, task.Id);
                        break;
                }
            });

        Assert.Equal(403, error.StatusCode);

        var stored = await fixture.Db.BusinessTasks
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .SingleAsync();

        Assert.Equal(task.Id, stored.Id);
        Assert.Equal("Original Task", stored.Title);
        Assert.Equal("To Do", stored.Status);
        Assert.Null(stored.CompletedAt);
    }
}
