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

public sealed class WorkspaceOwnershipTransferHttpCancellationTests
{
    [Fact]
    public async Task Owner_CanCancelAndIssueReplacement()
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

        var id = issuance.TransferId!.Value;
        var csrf = await LoginAsync(fixture, owner.Email!);

        var route =
            $"{WorkspaceRoute(workspace.Id)}/{id}/cancel";

        using var response = await PostAsync(
            fixture, route, csrf);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var replay = await PostAsync(
            fixture, route, csrf);

        Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        using var replacement = await IssueAsync(
            fixture, workspace.Id, recipient.Id, csrf);

        Assert.Equal(HttpStatusCode.Created, replacement.StatusCode);

        Assert.Equal(2, await fixture.Db.WorkspaceOwnershipTransfers
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }
}
