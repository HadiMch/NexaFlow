using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceStampTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("stale")]
    [InlineData("missing")]
    public async Task ProtectedIssuance_RequiresCurrentStamp(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var stamp = scenario switch
        {
            "valid" => owner.SecurityStamp,
            "stale" => Guid.NewGuid().ToString(),
            _ => null
        };

        var result = await CreateService(fixture.Db)
            .IssueAsync(
                workspace.Id,
                owner.Id,
                recipient.Id,
                expectedSecurityStamp: stamp,
                requirePasswordConfirmation: true);

        Assert.Equal(
            scenario == "valid"
                ? WorkspaceOwnershipTransferIssuanceStatus.Created
                : WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            result.Status);

        Assert.Equal(
            scenario == "valid" ? 1 : 0,
            await fixture.Db.WorkspaceOwnershipTransfers
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id));
    }
}
