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

public sealed class WorkspaceOwnershipTransferHttpSharedRateLimitTests
{
    [Fact]
    public async Task IssuanceAndAcceptance_ShareRateLimit()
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

        var csrf = await LoginAsync(fixture, recipient.Email!);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await IssueAsync(
                fixture, workspace.Id, owner.Id, csrf);

            Assert.Equal(
                HttpStatusCode.Forbidden, response.StatusCode);
        }

        using var limited = await PostAsync(
            fixture,
            $"{TransferRoute(issuance.TransferId!.Value)}/accept",
            csrf,
            new { password = AuthenticationTestFixture.Password });

        Assert.Equal(
            HttpStatusCode.TooManyRequests, limited.StatusCode);

        Assert.Null(await fixture.Db.WorkspaceOwnershipTransfers
            .Where(item => item.Id == issuance.TransferId)
            .Select(item => item.AcceptedAt)
            .SingleAsync());
    }
}
