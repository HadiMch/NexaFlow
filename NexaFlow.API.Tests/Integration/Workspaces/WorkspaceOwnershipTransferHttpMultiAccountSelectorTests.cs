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

public sealed class WorkspaceOwnershipTransferHttpMultiAccountSelectorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidSelector_CannotFallbackToOwner(
        bool unknown)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var account = await LoginIndependentAsync(
            fixture, owner.Email!);

        fixture.ClearSessionSelection();

        if (unknown)
        {
            fixture.SelectSession(Guid.NewGuid().ToString("N"));
        }

        using var rejected = await IssueAsync(
            fixture, workspace.Id, recipient.Id, account.Csrf);

        Assert.Equal(
            HttpStatusCode.Unauthorized, rejected.StatusCode);

        using var pending = await fixture.Client.GetAsync(
            $"{WorkspaceRoute(workspace.Id)}/pending");

        Assert.Equal(
            HttpStatusCode.Unauthorized, pending.StatusCode);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        fixture.SelectSession(account.SessionId);

        using var valid = await IssueAsync(
            fixture, workspace.Id, recipient.Id, account.Csrf);

        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
    }
}
