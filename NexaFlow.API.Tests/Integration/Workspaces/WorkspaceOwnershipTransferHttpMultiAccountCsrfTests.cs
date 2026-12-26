using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferMultiAccountTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpMultiAccountCsrfTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForeignSessionCsrf_CannotIssueTransfer(
        bool sameAccount)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var first = await LoginIndependentAsync(
            fixture,
            sameAccount ? owner.Email! : recipient.Email!);

        var second = await LoginIndependentAsync(
            fixture, owner.Email!);

        Assert.NotEqual(first.SessionId, second.SessionId);

        using var rejected = await IssueAsync(
            fixture, workspace.Id, recipient.Id, first.Csrf);

        Assert.Equal(
            HttpStatusCode.BadRequest, rejected.StatusCode);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        using var valid = await IssueAsync(
            fixture, workspace.Id, recipient.Id, second.Csrf);

        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
    }
}
