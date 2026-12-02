using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferSecurityConcurrencyTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferRoleMutationConcurrencyTests
{
    [Fact]
    public async Task FormerOwner_CannotCompleteOverlappingRoleChange()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var target = await fixture.CreateUserAsync("role-target");

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = target.Id,
                Role = WorkspaceRole.Member,
                CreatedAt = DateTime.UtcNow
            });

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var interceptor =
            new WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
                "AspNetUsers");

        await using var db =
            CreateContext(fixture.Db, interceptor);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var operation = new WorkspaceMembershipService(db, TimeProvider.System)
            .UpdateRoleAsync(
                workspace.Id, owner.Id, target.Id,
                WorkspaceRole.Admin, timeout.Token);

        var result = await InterleaveAsync(
            operation,
            interceptor,
            async () =>
            {
                Assert.Equal(
                    WorkspaceOwnershipTransferResponseResult.Accepted,
                    await CreateResponseService(fixture.Db)
                        .RespondAsync(
                            issuance.TransferId!.Value,
                            recipient.Id, true, timeout.Token));
            },
            timeout.Token);

        Assert.Null(result);

        Assert.Equal(WorkspaceRole.Member,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.UserId == target.Id)
                .Select(member => member.Role)
                .SingleAsync());
    }
}
