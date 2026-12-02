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

public sealed class WorkspaceOwnershipTransferHttpCsrfTests
{
    [Theory]
    [InlineData("create", false)]
    [InlineData("create", true)]
    [InlineData("accept", false)]
    [InlineData("accept", true)]
    [InlineData("decline", false)]
    [InlineData("decline", true)]
    [InlineData("cancel", false)]
    [InlineData("cancel", true)]
    public async Task Mutation_RequiresValidCsrf(
        string operation,
        bool invalid)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        Guid id = Guid.Empty;

        if (operation != "create")
        {
            var issuance = await CreateService(fixture.Db)
                .IssueAsync(workspace.Id, owner.Id, recipient.Id);

            Assert.Equal(
                WorkspaceOwnershipTransferIssuanceStatus.Created,
                issuance.Status);

            id = issuance.TransferId!.Value;
        }

        await LoginAsync(fixture,
            operation is "accept" or "decline"
                ? recipient.Email! : owner.Email!);

        var csrf = invalid ? "invalid-token" : null;

        var route = operation switch
        {
            "accept" => $"{TransferRoute(id)}/accept",
            "decline" => $"{TransferRoute(id)}/decline",
            "cancel" => $"{WorkspaceRoute(workspace.Id)}/{id}/cancel",
            _ => WorkspaceRoute(workspace.Id)
        };

        object? body = operation switch
        {
            "create" => new
            {
                recipientUserId = recipient.Id,
                password = AuthenticationTestFixture.Password
            },
            "accept" => new
            {
                password = AuthenticationTestFixture.Password
            },
            _ => null
        };

        using var response = await PostAsync(
            fixture, route, csrf, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var records = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(operation == "create" ? 0 : 1, records.Count);

        Assert.All(records, item =>
        {
            Assert.Null(item.AcceptedAt);
            Assert.Null(item.DeclinedAt);
            Assert.Null(item.CancelledAt);
        });
    }
}
