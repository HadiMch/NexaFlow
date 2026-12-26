using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceDepartureTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task NonOwner_CanLeaveWorkspace(WorkspaceRole role)
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == recipient.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(member => member.Role, role));

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.True(await service.LeaveWorkspaceAsync(
            workspace.Id, recipient.Id, CancellationToken.None));

        Assert.False(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == recipient.Id));

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == owner.Id &&
                      member.Role == WorkspaceRole.Owner));

        Assert.True(await fixture.Db.Workspaces.AnyAsync(
            item => item.Id == workspace.Id));

        Assert.False(await service.LeaveWorkspaceAsync(
            workspace.Id, recipient.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Owner_CannotLeaveWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, _) =
            await CreateParticipantsAsync(fixture);

        var service = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.False(await service.LeaveWorkspaceAsync(
            workspace.Id, owner.Id, CancellationToken.None));

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == owner.Id &&
                      member.Role == WorkspaceRole.Owner));
    }

    [Fact]
    public async Task Outsider_CannotLeaveAnotherWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, _, _) =
            await CreateParticipantsAsync(fixture);

        var outsider = await fixture.CreateUserAsync("departure-outsider");

        var service = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.False(await service.LeaveWorkspaceAsync(
            workspace.Id, outsider.Id, CancellationToken.None));
    }


    [Fact]
    public async Task Departure_CancelsPendingOwnershipTransfer()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var membership = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.True(await membership.LeaveWorkspaceAsync(
            workspace.Id, recipient.Id, CancellationToken.None));

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.NotNull(transfer.CancelledAt);
        Assert.Null(transfer.AcceptedAt);

        Assert.False(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == recipient.Id));

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            member => member.WorkspaceId == workspace.Id &&
                      member.UserId == owner.Id &&
                      member.Role == WorkspaceRole.Owner));
    }
}