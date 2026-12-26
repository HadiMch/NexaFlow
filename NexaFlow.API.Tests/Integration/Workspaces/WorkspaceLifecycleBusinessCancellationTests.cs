using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Customers;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleBusinessCancellationTests
{
    [Fact]
    public async Task CancellationAfterPersistence_RollsBackCustomerCreation()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "lifecycle-cancellation");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        using var cancellation =
            new CancellationTokenSource();

        var interceptor =
            new WorkspaceBusinessMutationCancellationInterceptor(
                cancellation);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        var service = new CustomerWriteService(db);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Cancelled Customer",
                    Email = "cancelled@example.com"
                },
                cancellation.Token));

        Assert.True(interceptor.Triggered);
        Assert.True(cancellation.IsCancellationRequested);

        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());

        Assert.False(await fixture.Db.Customers
            .AsNoTracking()
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.Email == "cancelled@example.com"));

        var retry = await new CustomerWriteService(fixture.Db)
            .CreateAsync(
                workspace.Id,
                new CreateCustomerDto
                {
                    Name = "Successful Retry",
                    Email = "retry@example.com"
                },
                CancellationToken.None);

        Assert.True(retry.Id > 0);

        Assert.True(await fixture.Db.Customers
            .AsNoTracking()
            .AnyAsync(item =>
                item.Id == retry.Id &&
                item.WorkspaceId == workspace.Id));
    }
}
