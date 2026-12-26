using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleLockTests
{
    [Fact]
    public async Task WithoutTransaction_Throws()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var service =
            new WorkspaceLifecycleLockService(fixture.Db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AcquireActiveAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Lock_RequiresActiveWorkspace(bool pending)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-lock");
        var workspace = await fixture.CreateWorkspaceAsync(user);

        if (pending)
        {
            await MarkPendingAsync(
                fixture, workspace.Id, user.Id);
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service =
            new WorkspaceLifecycleLockService(fixture.Db);

        Assert.Equal(
            !pending,
            await service.AcquireActiveAsync(workspace.Id));

        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidWorkspace_IsRejected(bool empty)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var service =
            new WorkspaceLifecycleLockService(fixture.Db);

        Assert.False(await service.AcquireActiveAsync(
            empty ? Guid.Empty : Guid.NewGuid()));

        await transaction.RollbackAsync();
    }
}
