using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpWorkspaceIsolationTests
{
    [Fact]
    public async Task Owner_CannotCancelUsingDifferentWorkspaceId()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var other = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, other.Id, owner.Id);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var id = issuance.TransferId!.Value;
        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture,
            $"{WorkspaceRoute(other.Id)}/{id}/cancel",
            csrf);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.Equal(1, await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .CountAsync(item => item.TransferId == id));
    }
}
