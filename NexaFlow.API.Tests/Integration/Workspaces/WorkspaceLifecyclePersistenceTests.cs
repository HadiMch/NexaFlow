using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecyclePersistenceTests
{
    [Fact]
    public async Task NewWorkspace_DefaultsToActive()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            stored.LifecycleStatus);

        Assert.Null(stored.DeletionRequestedAt);
        Assert.Null(stored.PurgeEligibleAt);
        Assert.Null(stored.DeletionRequestedByUserId);
    }

    [Fact]
    public async Task PendingDeletion_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-pending");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var now = DateTime.UtcNow;

        workspace.LifecycleStatus =
            WorkspaceLifecycleStatus.PendingDeletion;
        workspace.DeletionRequestedAt = now;
        workspace.PurgeEligibleAt = now.AddDays(30);
        workspace.DeletionRequestedByUserId = owner.Id;

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);

        Assert.NotNull(stored.DeletionRequestedAt);
        Assert.NotNull(stored.PurgeEligibleAt);

        Assert.Equal(
            TimeSpan.FromDays(30),
            stored.PurgeEligibleAt!.Value -
            stored.DeletionRequestedAt!.Value);

        Assert.Equal(owner.Id, stored.DeletionRequestedByUserId);
    }

    [Fact]
    public async Task PendingDeletion_CanReturnToActive()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-restore");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var updated = await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == owner.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    member => member.Role,
                    WorkspaceRole.Owner));

        Assert.Equal(1, updated);

        fixture.Db.ChangeTracker.Clear();

        workspace = await fixture.Db.Workspaces
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceRole.Owner,
            await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .Where(item =>
                    item.WorkspaceId == workspace.Id &&
                    item.UserId == owner.Id)
                .Select(item => item.Role)
                .SingleAsync());

        var now = DateTime.UtcNow;

        workspace.LifecycleStatus =
            WorkspaceLifecycleStatus.PendingDeletion;
        workspace.DeletionRequestedAt = now;
        workspace.PurgeEligibleAt = now.AddDays(30);
        workspace.DeletionRequestedByUserId = owner.Id;

        await fixture.Db.SaveChangesAsync();

        workspace.LifecycleStatus =
            WorkspaceLifecycleStatus.Active;
        workspace.DeletionRequestedAt = null;
        workspace.PurgeEligibleAt = null;
        workspace.DeletionRequestedByUserId = null;

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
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
                item.UserId == owner.Id &&
                item.Role == WorkspaceRole.Owner));
    }
}
