using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeAuditValidationTests
{
    [Fact]
    public async Task Purge_UsesSuppliedAdministratorIdentity()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-audit-actor");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        await service.PurgeAsync(
            workspace.Id,
            "administrator-123",
            "Approved permanent removal",
            CancellationToken.None);

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal("administrator-123", audit.PurgedByUserId);
        Assert.NotEqual(owner.Id, audit.PurgedByUserId);
    }

    [Fact]
    public async Task Purge_PreservesOriginalDeletionRequester()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-original-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        await service.PurgeAsync(
            workspace.Id,
            "administrator-456",
            "Approved permanent removal",
            CancellationToken.None);

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(owner.Id, audit.DeletionRequestedByUserId);
    }
}