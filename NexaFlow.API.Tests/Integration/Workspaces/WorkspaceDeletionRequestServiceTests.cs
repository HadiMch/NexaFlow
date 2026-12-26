using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceDeletionRequestServiceTests
{
    [Fact]
    public async Task Owner_CanRequestDeletion_AndReceivesThirtyDayRecoveryPeriod()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture,
            workspace.Id,
            owner.Id,
            WorkspaceRole.Owner);

        var before = DateTime.UtcNow;

        var service = new WorkspaceDeletionRequestService(
            fixture.Db,
            TimeProvider.System);

        var result = await service.RequestAsync(
            workspace.Id,
            owner.Id,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result.WorkspaceId);
        Assert.InRange(
            result.DeletionRequestedAt,
            before.AddSeconds(-1),
            DateTime.UtcNow.AddSeconds(1));

        Assert.Equal(
            TimeSpan.FromDays(30),
            result.PurgeEligibleAt - result.DeletionRequestedAt);

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);

        Assert.Equal(owner.Id, stored.DeletionRequestedByUserId);
        Assert.Equal(
            result.DeletionRequestedAt.Ticks / 10,
            stored.DeletionRequestedAt!.Value.Ticks / 10);

        Assert.Equal(
            result.PurgeEligibleAt.Ticks / 10,
            stored.PurgeEligibleAt!.Value.Ticks / 10);

        Assert.True(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task Admin_CannotRequestWorkspaceDeletion()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-admin-owner");
        var admin = await fixture.CreateUserAsync("deletion-admin");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = admin.Id,
            Role = WorkspaceRole.Admin,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        var service = new WorkspaceDeletionRequestService(
            fixture.Db,
            TimeProvider.System);

        var result = await service.RequestAsync(
            workspace.Id,
            admin.Id,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Member_CannotRequestWorkspaceDeletion()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-member-owner");
        var member = await fixture.CreateUserAsync("deletion-member");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            WorkspaceId = workspace.Id,
            UserId = member.Id,
            Role = WorkspaceRole.Member,
            CreatedAt = DateTime.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        var service = new WorkspaceDeletionRequestService(
            fixture.Db,
            TimeProvider.System);

        var result = await service.RequestAsync(
            workspace.Id,
            member.Id,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task RepeatedDeletionRequest_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-repeat");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture,
            workspace.Id,
            owner.Id,
            WorkspaceRole.Owner);

        var service = new WorkspaceDeletionRequestService(
            fixture.Db,
            TimeProvider.System);

        var first = await service.RequestAsync(
            workspace.Id,
            owner.Id,
            CancellationToken.None);

        var second = await service.RequestAsync(
            workspace.Id,
            owner.Id,
            CancellationToken.None);

        Assert.NotNull(first);
        Assert.Null(second);
    }
}
