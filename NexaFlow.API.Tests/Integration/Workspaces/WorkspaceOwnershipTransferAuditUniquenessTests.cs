using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAuditUniquenessTests
{
    [Theory]
    [InlineData(WorkspaceOwnershipTransferAuditType.Requested)]
    [InlineData(WorkspaceOwnershipTransferAuditType.Accepted)]
    [InlineData(WorkspaceOwnershipTransferAuditType.Declined)]
    [InlineData(WorkspaceOwnershipTransferAuditType.Cancelled)]
    public async Task DuplicateOrConflictingAudit_IsRejected(
        WorkspaceOwnershipTransferAuditType type)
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

        var id = issuance.TransferId!.Value;

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Accepted,
            await CreateResponseService(fixture.Db)
                .RespondAsync(id, recipient.Id, true));

        fixture.Db.WorkspaceOwnershipTransferAuditEvents.Add(
            new WorkspaceOwnershipTransferAuditEvent
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                TransferId = id,
                ActorUserId = recipient.Id,
                SessionId = Guid.NewGuid(),
                Type = type,
                OccurredAt = DateTime.UtcNow
            });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres =
            Assert.IsType<PostgresException>(exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.UniqueViolation, postgres.SqlState);

        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(2, await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .CountAsync(item => item.TransferId == id));
    }
}
