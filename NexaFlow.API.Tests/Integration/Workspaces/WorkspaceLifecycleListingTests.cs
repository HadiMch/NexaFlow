using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleListingTests
{
    [Fact]
    public async Task Owner_CanSeePendingDeletionWorkspaceAndRecoveryDeadline()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-list-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await fixture.Db.WorkspaceMemberships
            .Where(m =>
                m.WorkspaceId == workspace.Id &&
                m.UserId == owner.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(m => m.Role, WorkspaceRole.Owner));

        var requestedAt = DateTime.UtcNow.AddDays(-2);
        var eligibleAt = requestedAt.AddDays(30);

        await fixture.Db.Workspaces
            .Where(w => w.Id == workspace.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    w => w.LifecycleStatus,
                    WorkspaceLifecycleStatus.PendingDeletion)
                .SetProperty(
                    w => w.DeletionRequestedAt,
                    (DateTime?)requestedAt)
                .SetProperty(
                    w => w.PurgeEligibleAt,
                    (DateTime?)eligibleAt)
                .SetProperty(
                    w => w.DeletionRequestedByUserId,
                    owner.Id));

        var service = new WorkspaceService(fixture.Db);

        var result = await service.GetAllAsync(
            owner.Id,
            CancellationToken.None);

        var listed = Assert.Single(result, item => item.Id == workspace.Id);

        Assert.Equal("PendingDeletion", listed.LifecycleStatus);
        Assert.InRange(
            (eligibleAt - listed.PurgeEligibleAt!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1));
        Assert.InRange(
            (requestedAt - listed.DeletionRequestedAt!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1));
        Assert.Equal("Owner", listed.Role);
    }

    [Fact]
    public async Task Member_CannotSeePendingDeletionWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-list-owner");
        var member = await fixture.CreateUserAsync("lifecycle-list-member");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = member.Id,
                Role = WorkspaceRole.Member,
                CreatedAt = DateTime.UtcNow
            });

        await fixture.Db.SaveChangesAsync();

        var requestedAt = DateTime.UtcNow.AddDays(-2);

        await fixture.Db.Workspaces
            .Where(w => w.Id == workspace.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    w => w.LifecycleStatus,
                    WorkspaceLifecycleStatus.PendingDeletion)
                .SetProperty(
                    w => w.DeletionRequestedAt,
                    (DateTime?)requestedAt)
                .SetProperty(
                    w => w.PurgeEligibleAt,
                    (DateTime?)requestedAt.AddDays(30))
                .SetProperty(
                    w => w.DeletionRequestedByUserId,
                    owner.Id));

        var service = new WorkspaceService(fixture.Db);

        var result = await service.GetAllAsync(
            member.Id,
            CancellationToken.None);

        Assert.DoesNotContain(result, item => item.Id == workspace.Id);
    }
}
