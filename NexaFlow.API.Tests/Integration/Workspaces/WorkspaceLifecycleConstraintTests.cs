using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleConstraintTests
{
    [Theory]
    [InlineData("unknown-state")]
    [InlineData("active-request-time")]
    [InlineData("active-purge-time")]
    [InlineData("active-requester")]
    [InlineData("missing-request-time")]
    [InlineData("missing-purge-time")]
    [InlineData("missing-requester")]
    [InlineData("empty-requester")]
    [InlineData("blank-requester")]
    [InlineData("equal-deadline")]
    [InlineData("earlier-deadline")]
    public async Task InvalidLifecycleState_IsRejected(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-invalid");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var now = DateTime.UtcNow;

        if (scenario.StartsWith("active-"))
        {
            workspace.LifecycleStatus =
                WorkspaceLifecycleStatus.Active;
        }
        else
        {
            workspace.LifecycleStatus =
                WorkspaceLifecycleStatus.PendingDeletion;
            workspace.DeletionRequestedAt = now;
            workspace.PurgeEligibleAt = now.AddDays(30);
            workspace.DeletionRequestedByUserId = owner.Id;
        }

        switch (scenario)
        {
            case "unknown-state":
                workspace.LifecycleStatus =
                    (WorkspaceLifecycleStatus)99;
                break;
            case "active-request-time":
                workspace.DeletionRequestedAt = now;
                break;
            case "active-purge-time":
                workspace.PurgeEligibleAt = now.AddDays(30);
                break;
            case "active-requester":
                workspace.DeletionRequestedByUserId = owner.Id;
                break;
            case "missing-request-time":
                workspace.DeletionRequestedAt = null;
                break;
            case "missing-purge-time":
                workspace.PurgeEligibleAt = null;
                break;
            case "missing-requester":
                workspace.DeletionRequestedByUserId = null;
                break;
            case "empty-requester":
                workspace.DeletionRequestedByUserId = string.Empty;
                break;
            case "blank-requester":
                workspace.DeletionRequestedByUserId = "   ";
                break;
            case "equal-deadline":
                workspace.PurgeEligibleAt = now;
                break;
            case "earlier-deadline":
                workspace.PurgeEligibleAt = now.AddSeconds(-1);
                break;
            default:
                throw new InvalidOperationException(scenario);
        }

        fixture.Db.Workspaces.Update(workspace);

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var postgres = Assert.IsType<PostgresException>(
            error.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            "CK_Workspaces_LifecycleState",
            postgres.ConstraintName);

        var stored = await fixture.Db.Workspaces
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            stored.LifecycleStatus);

        Assert.Null(stored.DeletionRequestedAt);
        Assert.Null(stored.PurgeEligibleAt);
        Assert.Null(stored.DeletionRequestedByUserId);
    }
}
