using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationAvailabilityService(
    IOptions<WorkspaceInvitationDeliveryOptions> delivery,
    IHostEnvironment environment,
    IConfiguration configuration)
{
    public bool CanIssue()
    {
        return delivery.Value.Enabled ||
            (
                environment.IsEnvironment("Testing") &&
                configuration.GetValue<bool>(
                    "WorkspaceInvitations:AllowTestQueue")
            );
    }
}
