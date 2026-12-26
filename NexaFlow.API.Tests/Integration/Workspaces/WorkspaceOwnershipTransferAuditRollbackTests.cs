using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAuditRollbackTests
{
    [Theory]
    [InlineData("accept")]
    [InlineData("decline")]
    [InlineData("cancel")]
    [InlineData("remove")]
    public async Task CommitFailure_DoesNotPersistTerminalAudit(
        string operation)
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

        var interceptor =
            new WorkspaceOwnershipTransferCommitFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new AppDbContext(options);

        var id = issuance.TransferId!.Value;

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                switch (operation)
                {
                    case "accept":
                    case "decline":
                        await CreateResponseService(db).RespondAsync(
                            id, recipient.Id, operation == "accept");
                        break;

                    case "cancel":
                        await CreateCancellationService(db).CancelAsync(
                            workspace.Id, id, owner.Id);
                        break;

                    case "remove":
                        await new WorkspaceMembershipService(db, TimeProvider.System)
                            .RemoveMemberAsync(
                                workspace.Id, owner.Id,
                                recipient.Id, default);
                        break;
                }
            });

        Assert.True(interceptor.Triggered);

        var audit = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .SingleAsync(item => item.TransferId == id);

        Assert.Equal(
            WorkspaceOwnershipTransferAuditType.Requested,
            audit.Type);

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Null(transfer.AcceptedAt);
        Assert.Null(transfer.DeclinedAt);
        Assert.Null(transfer.CancelledAt);
    }
}
