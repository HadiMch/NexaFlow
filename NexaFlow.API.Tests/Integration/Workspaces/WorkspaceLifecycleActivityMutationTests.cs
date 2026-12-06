using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Services.CustomerActivities;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleActivityMutationTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task PendingWorkspace_BlocksActivityMutation(
        string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-activity");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var customer = await new CustomerWriteService(fixture.Db)
            .CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Activity Customer",
                    Email = "activity@example.com"
                },
                CancellationToken.None);

        var service = new CustomerActivityWriteService(fixture.Db);

        var activity = await service.CreateAsync(
            workspace.Id,
            new CreateCustomerActivityDto
            {
                CustomerId = customer.Id,
                Type = "Call",
                Description = "Original Activity"
            },
            CancellationToken.None);

        Assert.NotNull(activity);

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
                            new CreateCustomerActivityDto
                            {
                                CustomerId = customer.Id,
                                Type = "Call",
                                Description = "Blocked Activity"
                            },
                            CancellationToken.None);
                        break;

                    case "update":
                        await service.UpdateAsync(
                            workspace.Id,
                            activity.Id,
                            new UpdateCustomerActivityDto
                            {
                                Type = "Call",
                                Description = "Blocked Update"
                            },
                            CancellationToken.None);
                        break;

                    case "delete":
                        await service.DeleteAsync(
                            workspace.Id,
                            activity.Id,
                            CancellationToken.None);
                        break;
                }
            });

        Assert.Equal(403, error.StatusCode);

        var stored = await fixture.Db.CustomerActivities
            .AsNoTracking()
            .Where(item => item.CustomerId == customer.Id)
            .SingleAsync();

        Assert.Equal(activity.Id, stored.Id);
        Assert.Equal("Original Activity", stored.Description);
    }
}
