using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryConstraintTests
{
    [Theory]
    [InlineData("negative-attempts", "Attempts")]
    [InlineData("invalid-status", "Status")]
    [InlineData("early-next-attempt", "NextAttempt")]
    [InlineData("empty-id", "Identifiers")]
    [InlineData("empty-stamp", "Identifiers")]
    [InlineData("missing-token", "ProtectedToken")]
    [InlineData("blank-token", "ProtectedToken")]
    [InlineData("unexpected-lease", "Lease")]
    [InlineData("missing-lease", "Lease")]
    [InlineData("empty-lease", "Lease")]
    [InlineData("missing-lease-expiry", "Lease")]
    [InlineData("early-lease-expiry", "Lease")]
    [InlineData("unexpected-last-attempt", "LastAttempt")]
    [InlineData("missing-last-attempt", "LastAttempt")]
    [InlineData("early-last-attempt", "LastAttempt")]
    public async Task InvalidDelivery_IsRejected(
        string scenario,
        string constraint)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-constraint");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var delivery = CreateDelivery(invitation);

        fixture.Db.WorkspaceInvitations.Add(invitation);
        await fixture.Db.SaveChangesAsync();

        switch (scenario)
        {
            case "negative-attempts":
                delivery.AttemptCount = -1;
                break;

            case "invalid-status":
                delivery.Status =
                    (WorkspaceInvitationDeliveryStatus)99;
                delivery.ProtectedToken = null;
                break;

            case "early-next-attempt":
                delivery.NextAttemptAt =
                    delivery.CreatedAt.AddSeconds(-1);
                break;

            case "empty-id":
                delivery.Id = Guid.Empty;
                break;

            case "empty-stamp":
                delivery.ConcurrencyStamp = Guid.Empty;
                break;

            case "missing-token":
                delivery.ProtectedToken = null;
                break;

            case "blank-token":
                delivery.ProtectedToken = " ";
                break;

            case "unexpected-lease":
                delivery.LeaseId = Guid.NewGuid();
                break;

            case "missing-lease":
                MarkProcessing(delivery);
                delivery.LeaseId = null;
                break;

            case "empty-lease":
                MarkProcessing(delivery);
                delivery.LeaseId = Guid.Empty;
                break;

            case "missing-lease-expiry":
                MarkProcessing(delivery);
                delivery.LeaseExpiresAt = null;
                break;

            case "early-lease-expiry":
                MarkProcessing(delivery);
                delivery.LeaseExpiresAt = delivery.LastAttemptAt;
                break;

            case "unexpected-last-attempt":
                delivery.LastAttemptAt = delivery.CreatedAt;
                break;

            case "missing-last-attempt":
                delivery.AttemptCount = 1;
                break;

            case "early-last-attempt":
                delivery.AttemptCount = 1;
                delivery.LastAttemptAt =
                    delivery.CreatedAt.AddSeconds(-1);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(
            exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        if (scenario is "negative-attempts" or "invalid-status")
        {
            var allowedConstraints = scenario == "negative-attempts"
                ? new[] { "Attempts", "LastAttempt" }
                : new[] { "Status", "ProtectedToken" };

            Assert.Contains(
                postgres.ConstraintName,
                allowedConstraints.Select(name =>
                    $"CK_WorkspaceInvitationDeliveries_{name}"));
        }
        else
        {
            Assert.Equal(
                $"CK_WorkspaceInvitationDeliveries_{constraint}",
                postgres.ConstraintName);
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item => item.InvitationId == invitation.Id));
    }
}
