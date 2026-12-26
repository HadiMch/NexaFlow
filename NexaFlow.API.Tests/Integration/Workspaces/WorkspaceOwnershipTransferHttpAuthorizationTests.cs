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

public sealed class WorkspaceOwnershipTransferHttpAuthorizationTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("accept")]
    [InlineData("decline")]
    [InlineData("cancel")]
    [InlineData("read")]
    public async Task Outsider_CannotAccessTransfer(string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var outsider = await fixture.CreateUserAsync(
            "transfer-http-outsider");

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var id = issuance.TransferId!.Value;

        var csrf = await LoginAsync(fixture, outsider.Email!);

        using var response = operation switch
        {
            "create" => await IssueAsync(
                fixture, workspace.Id, recipient.Id, csrf),

            "accept" => await PostAsync(
                fixture, $"{TransferRoute(id)}/accept", csrf,
                new { password = AuthenticationTestFixture.Password }),

            "decline" => await PostAsync(
                fixture, $"{TransferRoute(id)}/decline", csrf),

            "cancel" => await PostAsync(
                fixture,
                $"{WorkspaceRoute(workspace.Id)}/{id}/cancel",
                csrf),

            _ => await fixture.Client.GetAsync(
                $"{WorkspaceRoute(workspace.Id)}/pending")
        };

        Assert.Equal(
            operation == "create"
                ? HttpStatusCode.Forbidden
                : HttpStatusCode.NotFound,
            response.StatusCode);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);
    }
}
