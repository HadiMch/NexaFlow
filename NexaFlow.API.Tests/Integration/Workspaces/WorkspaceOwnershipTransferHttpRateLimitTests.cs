using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpRateLimitTests
{
    [Fact]
    public async Task SensitiveRequests_AreRateLimited()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var csrf = await LoginAsync(fixture, owner.Email!);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await IssueAsync(
                fixture, workspace.Id, recipient.Id, csrf);

            Assert.Equal(
                attempt == 0
                    ? HttpStatusCode.Created
                    : HttpStatusCode.Conflict,
                response.StatusCode);
        }

        using var limited = await IssueAsync(
            fixture, workspace.Id, recipient.Id, csrf);

        Assert.Equal(
            HttpStatusCode.TooManyRequests, limited.StatusCode);

        Assert.Equal(1, await fixture.Db.WorkspaceOwnershipTransfers
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }
}
