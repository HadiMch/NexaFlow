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

public sealed class WorkspaceOwnershipTransferHttpValidationTests
{
    [Theory]
    [InlineData("missing-recipient")]
    [InlineData("missing-password")]
    [InlineData("oversized-recipient")]
    [InlineData("oversized-password")]
    [InlineData("empty-password")]
    public async Task InvalidRequest_DoesNotCreateTransfer(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var csrf = await LoginAsync(fixture, owner.Email!);

        object body = scenario switch
        {
            "missing-recipient" => new
            {
                password = AuthenticationTestFixture.Password
            },
            "missing-password" => new
            {
                recipientUserId = recipient.Id
            },
            _ => new
            {
                recipientUserId = scenario == "oversized-recipient"
                    ? new string('a', 451)
                    : recipient.Id,

                password = scenario switch
                {
                    "oversized-password" => new string('b', 257),
                    "empty-password" => "",
                    _ => AuthenticationTestFixture.Password
                }
            }
        };

        using var response = await PostAsync(
            fixture, WorkspaceRoute(workspace.Id), csrf, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}
