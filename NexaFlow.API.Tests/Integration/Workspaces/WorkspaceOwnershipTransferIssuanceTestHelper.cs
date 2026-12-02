using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferIssuanceTestHelper
{
    public static WorkspaceOwnershipTransferIssuanceTestAdapter CreateService(
        AppDbContext db,
        TimeProvider? clock = null)
    {
        var service = new WorkspaceOwnershipTransferIssuanceService(
            db,
            new WorkspaceOwnershipTransferEligibilityService(db),
            new WorkspaceOwnershipTransferLockService(db),
            new WorkspaceOwnershipTransferFactory(
                clock ?? TimeProvider.System),
            clock ?? TimeProvider.System);

        return new WorkspaceOwnershipTransferIssuanceTestAdapter(db, service);
    }

    public static async Task<(
        Workspace Workspace,
        ApplicationUser Owner,
        ApplicationUser Recipient)> CreateParticipantsAsync(
            AuthenticationTestFixture fixture,
            WorkspaceRole recipientRole = WorkspaceRole.Member)
    {
        var owner = await fixture.CreateUserAsync("transfer-owner");
        var recipient = await fixture.CreateUserAsync("transfer-recipient");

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

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = recipient.Id,
                Role = recipientRole
            });

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        return (workspace, owner, recipient);
    }
}
