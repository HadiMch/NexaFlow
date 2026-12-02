using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAcceptanceStampTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("stale")]
    [InlineData("missing")]
    public async Task ProtectedAcceptance_RequiresCurrentStamp(
        string scenario)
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

        var stamp = scenario switch
        {
            "valid" => recipient.SecurityStamp,
            "stale" => Guid.NewGuid().ToString(),
            _ => null
        };

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id,
                true,
                expectedSecurityStamp: stamp,
                requirePasswordConfirmation: true);

        Assert.Equal(
            scenario == "valid"
                ? WorkspaceOwnershipTransferResponseResult.Accepted
                : WorkspaceOwnershipTransferResponseResult.Unavailable,
            result);

        var currentOwner = await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.Role == WorkspaceRole.Owner)
            .Select(member => member.UserId)
            .SingleAsync();

        Assert.Equal(
            scenario == "valid" ? recipient.Id : owner.Id,
            currentOwner);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Equal(
            scenario == "valid",
            stored.AcceptedAt.HasValue);
    }
}
