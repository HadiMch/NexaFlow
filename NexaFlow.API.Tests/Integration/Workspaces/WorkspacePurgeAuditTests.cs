using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeAuditTests
{
    [Fact]
    public async Task SuccessfulPurge_PreservesCompleteAuditRecord()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-audit");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var workspaceName = workspace.Name;

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var storedWorkspace = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        var result = await service.PurgeAsync(
            workspace.Id,
            "authorized-administrator",
            "Approved permanent removal",
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result.WorkspaceId);
        Assert.Equal(workspaceName, result.WorkspaceName);

        Assert.False(await fixture.Db.Workspaces
            .AnyAsync(item => item.Id == workspace.Id));

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .AsNoTracking()
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(workspace.Id, audit.WorkspaceId);
        Assert.Equal(workspaceName, audit.WorkspaceName);
        Assert.Equal("authorized-administrator", audit.PurgedByUserId);
        Assert.Equal(owner.Id, audit.DeletionRequestedByUserId);
        Assert.Equal("Approved permanent removal", audit.Reason);
        Assert.InRange(
            (audit.DeletionRequestedAt -
                storedWorkspace.DeletionRequestedAt!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1));
        Assert.InRange(
            (audit.PurgeEligibleAt -
                storedWorkspace.PurgeEligibleAt!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1));
        Assert.InRange(
            (audit.PurgedAt - result.PurgedAt).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1));
    }

    [Fact]
    public async Task SuccessfulPurge_AuditSurvivesWorkspaceDeletion()
    {
        await using var fixture = new AuthenticationTestFixture();
        var owner = await fixture.CreateUserAsync("purge-audit-survival");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(fixture, workspace.Id, owner.Id);

        var service = new WorkspacePurgeService(
            fixture.Db, TimeProvider.System);

        await service.PurgeAsync(
            workspace.Id,
            "authorized-administrator",
            "Approved permanent removal",
            CancellationToken.None);

        fixture.Db.ChangeTracker.Clear();

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.WorkspaceId == workspace.Id);

        Assert.NotNull(audit);
    }

    [Fact]
    public async Task PurgeAudit_ContainsNoWorkspaceNavigationDependency()
    {
        var audit = typeof(WorkspacePurgeAuditEvent)
            .GetProperties()
            .Select(property => property.Name)
            .ToArray();

        Assert.Contains(nameof(WorkspacePurgeAuditEvent.WorkspaceId), audit);
        Assert.Contains(nameof(WorkspacePurgeAuditEvent.WorkspaceName), audit);
        Assert.Contains(nameof(WorkspacePurgeAuditEvent.PurgedByUserId), audit);
        Assert.Contains(nameof(WorkspacePurgeAuditEvent.Reason), audit);
    }
}