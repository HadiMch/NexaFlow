using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleBusinessRollbackTests
{
    [Fact]
    public async Task CommitFailure_RollsBackCustomerCreation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-rollback");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var interceptor =
            new WorkspaceBusinessMutationCommitFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        var service = new CustomerWriteService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Rollback Customer",
                    Email = "rollback@example.com"
                },
                CancellationToken.None));

        Assert.True(interceptor.Triggered);
        Assert.Empty(db.ChangeTracker.Entries());

        Assert.False(await fixture.Db.Customers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        var retry = await new CustomerWriteService(fixture.Db)
            .CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Rollback Customer",
                    Email = "rollback@example.com"
                },
                CancellationToken.None);

        Assert.True(retry.Id > 0);

        Assert.True(await fixture.Db.Customers
            .AnyAsync(item =>
                item.Id == retry.Id &&
                item.WorkspaceId == workspace.Id));
    }
}
