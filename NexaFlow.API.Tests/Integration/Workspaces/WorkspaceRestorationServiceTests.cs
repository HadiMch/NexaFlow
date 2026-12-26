using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationServiceTests
{
    [Fact]
    public async Task Owner_CanRestorePendingWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        var deletion = new WorkspaceDeletionRequestService(
            fixture.Db, TimeProvider.System);

        Assert.NotNull(await deletion.RequestAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        var service = new WorkspaceRestorationService(
            fixture.Db, TimeProvider.System);

        var result = await service.RestoreAsync(
            workspace.Id, owner.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result.WorkspaceId);

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            stored.LifecycleStatus);

        Assert.Null(stored.DeletionRequestedAt);
        Assert.Null(stored.PurgeEligibleAt);
        Assert.Null(stored.DeletionRequestedByUserId);

        Assert.True(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == owner.Id));
    }

    [Fact]
    public async Task Admin_CannotRestoreWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-admin-owner");
        var admin = await fixture.CreateUserAsync("restore-admin");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = admin.Id,
            Role = WorkspaceRole.Admin,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        var deletion = new WorkspaceDeletionRequestService(
            fixture.Db, TimeProvider.System);

        Assert.NotNull(await deletion.RequestAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        var service = new WorkspaceRestorationService(
            fixture.Db, TimeProvider.System);

        var result = await service.RestoreAsync(
            workspace.Id, admin.Id, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Member_CannotRestoreWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-member-owner");
        var member = await fixture.CreateUserAsync("restore-member");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = member.Id,
            Role = WorkspaceRole.Member,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        var deletion = new WorkspaceDeletionRequestService(
            fixture.Db, TimeProvider.System);

        Assert.NotNull(await deletion.RequestAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        var service = new WorkspaceRestorationService(
            fixture.Db, TimeProvider.System);

        Assert.Null(await service.RestoreAsync(
            workspace.Id, member.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ExpiredRecoveryPeriod_CannotRestoreWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-expired");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        var deletion = new WorkspaceDeletionRequestService(
            fixture.Db, TimeProvider.System);

        Assert.NotNull(await deletion.RequestAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        var expiredAt = DateTime.UtcNow.AddSeconds(-1);
        var expiredRequestedAt = expiredAt.AddDays(-30);

        await fixture.Db.Workspaces
            .Where(item => item.Id == workspace.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.DeletionRequestedAt,
                    (DateTime?)expiredRequestedAt)
                .SetProperty(
                    item => item.PurgeEligibleAt,
                    (DateTime?)expiredAt));

        var service = new WorkspaceRestorationService(
            fixture.Db, TimeProvider.System);

        Assert.Null(await service.RestoreAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);
    }

    [Fact]
    public async Task ActiveWorkspace_CannotBeRestoredAgain()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-repeat");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        var service = new WorkspaceRestorationService(
            fixture.Db, TimeProvider.System);

        Assert.Null(await service.RestoreAsync(
            workspace.Id, owner.Id, CancellationToken.None));
    }
}
