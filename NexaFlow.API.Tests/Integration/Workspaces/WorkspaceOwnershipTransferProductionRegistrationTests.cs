using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferProductionRegistrationTests
{
    [Fact]
    public void ProductionRegistration_ResolvesTransferServices()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var scope =
            factory.Services.CreateScope();

        var services = scope.ServiceProvider;

        Type[] required =
        [
            typeof(WorkspaceOwnershipTransferFactory),
            typeof(WorkspaceOwnershipTransferEligibilityService),
            typeof(WorkspaceOwnershipTransferLockService),
            typeof(WorkspaceOwnershipTransferIssuanceService),
            typeof(WorkspaceOwnershipTransferVerificationService),
            typeof(WorkspaceOwnershipTransferConsumptionService),
            typeof(WorkspaceOwnershipTransferRoleService),
            typeof(WorkspaceOwnershipTransferInvitationService),
            typeof(WorkspaceOwnershipTransferResponseService),
            typeof(WorkspaceOwnershipTransferCancellationService),
            typeof(WorkspaceOwnershipTransferReadService),
            typeof(WorkspaceOwnershipTransferSecurityGuard),
            typeof(WorkspaceOwnershipTransferSessionGuard),
            typeof(WorkspaceOwnershipTransferActorResolver),
            typeof(WorkspaceOwnershipTransferPasswordService),
            typeof(WorkspaceOwnershipTransferProtectedIssuanceService),
            typeof(WorkspaceOwnershipTransferProtectedResponseService)
        ];

        foreach (var type in required)
        {
            Assert.NotNull(services.GetRequiredService(type));
        }
    }
}
