using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationProductionRegistrationTests
{
    [Fact]
    public void ProductionRegistration_ResolvesInvitationServices()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var scope =
            factory.Services.CreateScope();

        var services = scope.ServiceProvider;

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationTokenService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationTokenProtector>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationLinkBuilder>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationMessageFactory>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryWriter>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationIssuanceService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationEligibilityService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationLimitService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationReplacementService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationRetryDelayCalculator>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryClaimService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryLeaseService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryCompletionService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryFailureService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryRecoveryService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryReconciliationService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryEligibilityService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryPreparationService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryProcessor>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryRetentionService>());

        Assert.NotNull(services.GetRequiredService<
            WorkspaceInvitationDeliveryBatchProcessor>());
    }
}
