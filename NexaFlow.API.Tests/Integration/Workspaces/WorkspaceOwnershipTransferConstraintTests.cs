using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferConstraintTests
{
    [Theory]
    [InlineData("expiration", "Expiration")]
    [InlineData("terminal", "TerminalState")]
    [InlineData("accepted-before", "AcceptedAt")]
    [InlineData("accepted-expired", "AcceptedAt")]
    [InlineData("declined-before", "DeclinedAt")]
    [InlineData("declined-expired", "DeclinedAt")]
    [InlineData("cancelled-before", "CancelledAt")]
    [InlineData("same-user", "Participants")]
    [InlineData("empty-owner", "Participants")]
    [InlineData("empty-recipient", "Participants")]
    [InlineData("empty-id", "Identifiers")]
    [InlineData("empty-stamp", "Identifiers")]
    public async Task InvalidTransfer_IsRejected(
        string scenario,
        string constraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-constraint");
        var recipient = await fixture.CreateUserAsync("transfer-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        switch (scenario)
        {
            case "expiration":
                transfer.ExpiresAt = transfer.CreatedAt;
                break;
            case "terminal":
                transfer.AcceptedAt = transfer.CreatedAt;
                transfer.DeclinedAt = transfer.CreatedAt;
                break;
            case "accepted-before":
                transfer.AcceptedAt = transfer.CreatedAt.AddSeconds(-1);
                break;
            case "accepted-expired":
                transfer.AcceptedAt = transfer.ExpiresAt;
                break;
            case "declined-before":
                transfer.DeclinedAt = transfer.CreatedAt.AddSeconds(-1);
                break;
            case "declined-expired":
                transfer.DeclinedAt = transfer.ExpiresAt;
                break;
            case "cancelled-before":
                transfer.CancelledAt = transfer.CreatedAt.AddSeconds(-1);
                break;
            case "same-user":
                transfer.RecipientUserId = owner.Id;
                break;
            case "empty-owner":
                transfer.RequestedByUserId = " ";
                break;
            case "empty-recipient":
                transfer.RecipientUserId = " ";
                break;
            case "empty-id":
                transfer.Id = Guid.Empty;
                break;
            case "empty-stamp":
                transfer.ConcurrencyStamp = Guid.Empty;
                break;
            default:
                throw new InvalidOperationException(scenario);
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var postgres = Assert.IsType<PostgresException>(
            error.InnerException);

        Assert.Equal(PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            $"CK_WorkspaceOwnershipTransfers_{constraint}",
            postgres.ConstraintName);
    }
}
