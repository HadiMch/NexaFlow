using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceSecurityTests
{
    [Theory]
    [InlineData("non-owner")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    [InlineData("inactive-recipient")]
    [InlineData("missing-workspace")]
    [InlineData("removed-recipient")]
    public async Task UnauthorizedIssuance_IsRejected(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var ownerId = owner.Id;
        var recipientId = recipient.Id;
        var workspaceId = workspace.Id;

        switch (scenario)
        {
            case "non-owner":
                ownerId = recipient.Id;
                recipientId = owner.Id;
                break;
            case "outsider":
                recipientId = (
                    await fixture.CreateUserAsync("outsider")).Id;
                break;
            case "inactive-owner":
            case "inactive-recipient":
                var inactiveId = scenario == "inactive-owner"
                    ? owner.Id
                    : recipient.Id;

                await fixture.Db.Users
                    .Where(user => user.Id == inactiveId)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.IsActive, false));
                break;
            case "missing-workspace":
                workspaceId = Guid.NewGuid();
                break;
            case "removed-recipient":
                await fixture.Db.WorkspaceMemberships
                    .Where(member =>
                        member.WorkspaceId == workspace.Id &&
                        member.UserId == recipient.Id)
                    .ExecuteDeleteAsync();
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateService(fixture.Db)
            .IssueAsync(workspaceId, ownerId, recipientId);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            result.Status);

        Assert.Null(result.TransferId);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id ||
                item.WorkspaceId == workspaceId));
    }
}
