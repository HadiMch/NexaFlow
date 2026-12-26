using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeRejectionTests
{
    [Fact]
    public async Task ActiveWorkspace_CannotBePurged()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-active");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            workspace.Id, "admin", "Approved permanent removal",
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task NonexistentWorkspace_CannotBePurged()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            Guid.NewGuid(), "admin", "Approved permanent removal",
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task RepeatedPurge_CannotDeleteAuditHistory()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-repeat");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var first = await service.PurgeAsync(
            workspace.Id, "admin", "Approved permanent removal",
            CancellationToken.None);

        Assert.NotNull(first);

        var second = await service.PurgeAsync(
            workspace.Id, "admin", "Repeated removal",
            CancellationToken.None);

        Assert.Null(second);

        Assert.Single(fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id));
    }

    [Theory]
    [InlineData("", "Approved permanent removal")]
    [InlineData("admin", "")]
    [InlineData(" ", "Approved permanent removal")]
    public async Task InvalidArguments_AreRejected(
        string administratorId,
        string reason)
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            Guid.NewGuid(), administratorId, reason,
            CancellationToken.None);

        Assert.Null(result);
    }
}