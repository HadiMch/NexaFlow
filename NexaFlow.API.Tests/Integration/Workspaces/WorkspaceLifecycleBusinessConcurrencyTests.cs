using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleBusinessConcurrencyTests
{
    [Fact]
    public async Task DeletionStateWins_BusinessMutationIsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-race");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "Workspaces");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var mutationDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var service = new CustomerWriteService(mutationDb);

        var mutation = service.CreateAsync(
            workspace.Id,
            new CreateCustomerDto
            {
                Name = "Concurrent Customer",
                Email = "concurrent@example.com"
            },
            timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            await MarkPendingAsync(
                fixture, workspace.Id, owner.Id);
        }
        finally
        {
            interceptor.Release();
        }

        var error = await Assert.ThrowsAsync<BadHttpRequestException>(
            async () => { await mutation; });

        Assert.Equal(403, error.StatusCode);

        Assert.False(await fixture.Db.Customers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.Null(mutationDb.Database.CurrentTransaction);
        Assert.False(mutationDb.ChangeTracker.HasChanges());
    }
}
