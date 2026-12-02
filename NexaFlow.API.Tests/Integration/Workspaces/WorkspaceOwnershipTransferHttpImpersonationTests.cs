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

public sealed class WorkspaceOwnershipTransferHttpImpersonationTests
{
    [Fact]
    public async Task SuppliedActorIdentity_CannotOverrideAuthentication()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var ownerSession =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, owner.Id);

        var csrf = await LoginAsync(fixture, recipient.Email!);

        using var response = await PostAsync(
            fixture,
            WorkspaceRoute(workspace.Id),
            csrf,
            new
            {
                recipientUserId = recipient.Id,
                password = AuthenticationTestFixture.Password,
                ownerId = owner.Id,
                actorUserId = owner.Id,
                userId = owner.Id,
                sessionId = ownerSession
            });

        Assert.Contains(response.StatusCode, new[]
        {
            HttpStatusCode.BadRequest,
            HttpStatusCode.Forbidden
        });

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}
