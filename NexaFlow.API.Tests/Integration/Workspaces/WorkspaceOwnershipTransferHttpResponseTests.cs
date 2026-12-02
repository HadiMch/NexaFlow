using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpResponseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Recipient_CanRespondToTransfer(bool accept)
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

        var csrf = await LoginAsync(fixture, recipient.Email!);

        using var pending = await fixture.Client.GetAsync(
            $"{WorkspaceRoute(workspace.Id)}/pending");

        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);

        var route = $"{TransferRoute(id)}/" +
            (accept ? "accept" : "decline");

        object? body = accept
            ? new { password = AuthenticationTestFixture.Password }
            : null;

        using var response = await PostAsync(
            fixture, route, csrf, body);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Equal(accept, stored.AcceptedAt.HasValue);
        Assert.Equal(!accept, stored.DeclinedAt.HasValue);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            accept ? recipient.Id : owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());

        using var replay = await PostAsync(
            fixture, route, csrf, body);

        Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);

        using var completed = await fixture.Client.GetAsync(
            $"{WorkspaceRoute(workspace.Id)}/pending");

        Assert.Equal(HttpStatusCode.NotFound, completed.StatusCode);
    }
}
