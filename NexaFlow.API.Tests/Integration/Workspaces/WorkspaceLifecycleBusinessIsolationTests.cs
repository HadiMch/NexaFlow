using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleBusinessIsolationTests
{
    [Fact]
    public async Task PendingWorkspace_DoesNotBlockActiveWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("business-isolation");

        var pending = await fixture.CreateWorkspaceAsync(owner);
        var active = await fixture.CreateWorkspaceAsync(owner);

        await MarkPendingAsync(
            fixture, pending.Id, owner.Id);

        var service = new CustomerWriteService(fixture.Db);

        var dto = new CreateCustomerDto
        {
            Name = "Isolated Customer",
            Email = "isolated@example.com"
        };

        var error = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => service.CreateAsync(
                pending.Id, dto, CancellationToken.None));

        Assert.Equal(403, error.StatusCode);

        var created = await service.CreateAsync(
            active.Id, dto, CancellationToken.None);

        Assert.Equal(active.Id, created.WorkspaceId);

        Assert.False(await fixture.Db.Customers
            .AnyAsync(item => item.WorkspaceId == pending.Id));

        Assert.True(await fixture.Db.Customers
            .AnyAsync(item =>
                item.Id == created.Id &&
                item.WorkspaceId == active.Id));
    }
}
