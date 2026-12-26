using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceInvitationDeliveryPreparationTestHelper
{
    public WorkspaceInvitationDeliveryQueueTestHelper Queue { get; } =
        new();

    public WorkspaceInvitationIssuanceTestHelper Security { get; } =
        new();

    public WorkspaceInvitationDeliveryPreparationService CreateService(
        AuthenticationTestFixture fixture,
        WorkspaceInvitationMessageFactory messages)
    {
        var leases = Queue.CreateLeases(fixture.Db);

        return new WorkspaceInvitationDeliveryPreparationService(
            leases,
            new WorkspaceInvitationDeliveryEligibilityService(
                fixture.Db,
                leases,
                Queue.Clock),
            Security.Protector,
            Security.Tokens,
            messages);
    }

    public string AssignToken(
        AuthenticationTestFixture fixture,
        WorkspaceInvitationDelivery delivery)
    {
        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        var token = Security.Tokens.GenerateToken();

        invitation.TokenHash = Security.Tokens.HashToken(token);

        delivery.ProtectedToken = Security.Protector.Protect(
            invitation.Id, token);

        return token;
    }
}
