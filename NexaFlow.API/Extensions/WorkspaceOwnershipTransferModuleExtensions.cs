using Microsoft.Extensions.DependencyInjection.Extensions;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Extensions;

public static class WorkspaceOwnershipTransferModuleExtensions
{
    public static IServiceCollection AddWorkspaceOwnershipTransferModule(
        this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddScoped<WorkspaceOwnershipTransferFactory>();
        services.AddScoped<WorkspaceOwnershipTransferEligibilityService>();
        services.AddScoped<WorkspaceOwnershipTransferLockService>();
        services.AddScoped<WorkspaceOwnershipTransferIssuanceService>();

        services.AddScoped<WorkspaceOwnershipTransferVerificationService>();
        services.AddScoped<WorkspaceOwnershipTransferConsumptionService>();
        services.AddScoped<WorkspaceOwnershipTransferRoleService>();
        services.AddScoped<WorkspaceOwnershipTransferInvitationService>();
        services.AddScoped<WorkspaceOwnershipTransferResponseService>();

        services.AddScoped<WorkspaceOwnershipTransferCancellationService>();
        services.AddScoped<WorkspaceOwnershipTransferReadService>();

        services.AddScoped<WorkspaceOwnershipTransferSecurityGuard>();
        services.AddScoped<WorkspaceOwnershipTransferSessionGuard>();
        services.AddScoped<WorkspaceOwnershipTransferActorResolver>();
        services.AddScoped<WorkspaceOwnershipTransferPasswordService>();
        services.AddScoped<WorkspaceOwnershipTransferProtectedIssuanceService>();
        services.AddScoped<WorkspaceOwnershipTransferProtectedResponseService>();

        return services;
    }
}
