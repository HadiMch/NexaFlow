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

public sealed class WorkspaceOwnershipTransferHttpPasswordTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task IncorrectPassword_PreventsMutation(bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        const string wrongPassword = "IncorrectPassword!987";

        if (accept)
        {
            var issuance = await CreateService(fixture.Db)
                .IssueAsync(workspace.Id, owner.Id, recipient.Id);

            Assert.Equal(
                WorkspaceOwnershipTransferIssuanceStatus.Created,
                issuance.Status);

            var csrf = await LoginAsync(fixture, recipient.Email!);

            using var response = await PostAsync(
                fixture,
                $"{TransferRoute(issuance.TransferId!.Value)}/accept",
                csrf,
                new { password = wrongPassword });

            Assert.Equal(
                HttpStatusCode.Forbidden, response.StatusCode);
        }
        else
        {
            var csrf = await LoginAsync(fixture, owner.Email!);

            using var response = await IssueAsync(
                fixture, workspace.Id, recipient.Id,
                csrf, wrongPassword);

            Assert.Equal(
                HttpStatusCode.Forbidden, response.StatusCode);
        }

        var records = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(accept ? 1 : 0, records.Count);

        Assert.All(records, item =>
        {
            Assert.Null(item.AcceptedAt);
            Assert.Null(item.DeclinedAt);
            Assert.Null(item.CancelledAt);
        });
    }
}
