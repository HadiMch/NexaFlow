using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceInvitationDeliveryProcessorTestHelper
{
    public static WorkspaceInvitationDeliveryProcessor CreateProcessor(
        AuthenticationTestFixture fixture,
        WorkspaceInvitationDeliveryPreparationTestHelper helper,
        IEmailSender? sender = null,
        int maxAttempts = 5)
    {
        using var scope = fixture.CreateIndependentScope();

        var messages = scope.ServiceProvider
            .GetRequiredService<WorkspaceInvitationMessageFactory>();

        var clock = helper.Queue.Clock;
        var leases = helper.Queue.CreateLeases(fixture.Db);

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions
            {
                MaxAttempts = maxAttempts
            });

        return new WorkspaceInvitationDeliveryProcessor(
            helper.Queue.CreateClaims(fixture.Db, maxAttempts),
            helper.CreateService(fixture, messages),
            new WorkspaceInvitationDeliveryEligibilityService(
                fixture.Db, leases, clock),
            new WorkspaceInvitationDeliveryCompletionService(
                leases, clock),
            new WorkspaceInvitationDeliveryFailureService(
                leases,
                new WorkspaceInvitationRetryDelayCalculator(options),
                options,
                clock),
            sender ?? fixture.EmailSender,
            clock,
            NullLogger<WorkspaceInvitationDeliveryProcessor>.Instance);
    }
}
