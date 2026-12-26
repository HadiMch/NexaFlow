using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAuditConstraintTests
{
    [Theory]
    [InlineData("empty-id")]
    [InlineData("empty-actor")]
    [InlineData("invalid-type")]
    [InlineData("missing-session")]
    [InlineData("empty-session")]
    [InlineData("removal-with-session")]
    public async Task InvalidAuditEvent_IsRejected(string scenario)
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

        var item = new WorkspaceOwnershipTransferAuditEvent
        {
            Id = scenario == "empty-id"
                ? Guid.Empty : Guid.NewGuid(),

            WorkspaceId = workspace.Id,
            TransferId = issuance.TransferId!.Value,

            ActorUserId = scenario == "empty-actor"
                ? " " : owner.Id,

            Type = scenario switch
            {
                "invalid-type" => (WorkspaceOwnershipTransferAuditType)99,
                "removal-with-session" =>
                    WorkspaceOwnershipTransferAuditType.RecipientRemoved,
                _ => WorkspaceOwnershipTransferAuditType.Cancelled
            },

            SessionId = scenario switch
            {
                "missing-session" => null,
                "empty-session" => Guid.Empty,
                _ => Guid.NewGuid()
            },

            OccurredAt = DateTime.UtcNow
        };

        fixture.Db.WorkspaceOwnershipTransferAuditEvents.Add(item);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres =
            Assert.IsType<PostgresException>(exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation, postgres.SqlState);

        fixture.Db.ChangeTracker.Clear();
    }
}
