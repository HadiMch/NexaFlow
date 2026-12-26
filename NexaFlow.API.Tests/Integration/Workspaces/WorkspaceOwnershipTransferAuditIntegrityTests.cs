using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAuditIntegrityTests
{
    [Theory]
    [InlineData("missing-transfer")]
    [InlineData("wrong-workspace")]
    public async Task InvalidAuditReference_IsRejected(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var other = await fixture.CreateWorkspaceAsync(owner);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        fixture.Db.WorkspaceOwnershipTransferAuditEvents.Add(
            new WorkspaceOwnershipTransferAuditEvent
            {
                Id = Guid.NewGuid(),

                WorkspaceId = scenario == "wrong-workspace"
                    ? other.Id : workspace.Id,

                TransferId = scenario == "missing-transfer"
                    ? Guid.NewGuid() : issuance.TransferId!.Value,

                ActorUserId = owner.Id,
                SessionId = Guid.NewGuid(),
                Type = WorkspaceOwnershipTransferAuditType.Cancelled,
                OccurredAt = DateTime.UtcNow
            });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres =
            Assert.IsType<PostgresException>(exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            postgres.SqlState);

        Assert.Equal(
            "FK_OwnershipAudit_Workspace_Transfer",
            postgres.ConstraintName);

        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(1, await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .CountAsync(item =>
                item.TransferId == issuance.TransferId));
    }
}
