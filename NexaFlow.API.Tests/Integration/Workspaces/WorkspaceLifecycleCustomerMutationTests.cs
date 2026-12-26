using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleCustomerMutationTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task PendingWorkspace_BlocksCustomerMutation(
        string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-customer");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        var service = new CustomerWriteService(fixture.Db);

        var customer = await service.CreateAsync(
            workspace.Id,
            new CreateCustomerDto
            {
                Name = "Original Customer",
                Email = "original@example.com",
                Phone = "12345678"
            },
            CancellationToken.None);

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
                            new CreateCustomerDto
                            {
                                Name = "Blocked Customer",
                                Email = "blocked@example.com"
                            },
                            CancellationToken.None);
                        break;

                    case "update":
                        await service.UpdateAsync(
                            workspace.Id,
                            customer.Id,
                            new UpdateCustomerDto
                            {
                                Name = "Blocked Update",
                                Email = "changed@example.com"
                            },
                            CancellationToken.None);
                        break;

                    case "delete":
                        await service.DeleteAsync(
                            workspace.Id,
                            customer.Id,
                            CancellationToken.None);
                        break;
                }
            });

        Assert.Equal(403, error.StatusCode);

        var stored = await fixture.Db.Customers
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .SingleAsync();

        Assert.Equal(customer.Id, stored.Id);
        Assert.Equal("Original Customer", stored.Name);
        Assert.Equal("original@example.com", stored.Email);
    }
}
