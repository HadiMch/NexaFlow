using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseSecurityTests
{
    [Theory]
    [InlineData("owner", true)]
    [InlineData("owner", false)]
    [InlineData("outsider", true)]
    [InlineData("outsider", false)]
    [InlineData("other-member", true)]
    [InlineData("other-member", false)]
    public async Task WrongRecipient_CannotRespond(
        string scenario,
        bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var actorId = owner.Id;

        if (scenario != "owner")
        {
            var actor = await fixture.CreateUserAsync(
                "unauthorized-responder");

            actorId = actor.Id;

            if (scenario == "other-member")
            {
                fixture.Db.WorkspaceMemberships.Add(
                    new WorkspaceMembership
                    {
                        WorkspaceId = workspace.Id,
                        UserId = actorId,
                        Role = WorkspaceRole.Admin
                    });

                await fixture.Db.SaveChangesAsync();
            }
        }

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(
                issuance.TransferId!.Value,
                actorId,
                accept);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }
}
