using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationSecurityTests
{
    [Theory]
    [InlineData("member")]
    [InlineData("admin")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    public async Task UnauthorizedActor_CannotCancel(string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(
                fixture,
                scenario == "admin"
                    ? WorkspaceRole.Admin
                    : WorkspaceRole.Member);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var actorId = recipient.Id;

        if (scenario == "outsider")
        {
            actorId = (await fixture.CreateUserAsync("outsider")).Id;
        }

        if (scenario == "inactive-owner")
        {
            actorId = owner.Id;

            await fixture.Db.Users
                .Where(user => user.Id == owner.Id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(user => user.IsActive, false));
        }

        fixture.Db.ChangeTracker.Clear();

        var service =
            WorkspaceOwnershipTransferCancellationTestHelper.CreateCancellationService(fixture.Db);

        var result = await service.CancelAsync(
            workspace.Id, issuance.TransferId!.Value, actorId);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Forbidden,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
    }
}
