using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpIssuanceTests
{
    [Fact]
    public async Task Owner_CanRequestAndReadPendingTransfer()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await IssueAsync(
            fixture, workspace.Id, recipient.Id, csrf);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(owner.Id, transfer.RequestedByUserId);
        Assert.Equal(recipient.Id, transfer.RecipientUserId);
        Assert.Null(transfer.AcceptedAt);

        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            transfer.Id,
            body.RootElement.GetProperty("id").GetGuid());

        using var pending = await fixture.Client.GetAsync(
            $"{WorkspaceRoute(workspace.Id)}/pending");

        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        Assert.True(pending.Headers.CacheControl?.NoStore);

        using var repeated = await IssueAsync(
            fixture, workspace.Id, recipient.Id, csrf);

        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());

        Assert.Equal(1, await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .CountAsync(item => item.TransferId == transfer.Id));
    }
}
