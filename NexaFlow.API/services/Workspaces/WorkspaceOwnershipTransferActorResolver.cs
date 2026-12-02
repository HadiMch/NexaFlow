using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Services.Workspaces;

public sealed record WorkspaceOwnershipTransferActor(
    string UserId,
    Guid SessionId);

public sealed class WorkspaceOwnershipTransferActorResolver(
    UserManager<ApplicationUser> userManager)
{
    public async Task<WorkspaceOwnershipTransferActor?>
        ResolveAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !AccountSessionAuthenticatedContext.TryGetSessionId(
                context, out var sessionId))
        {
            return null;
        }

        var user = await userManager.GetUserAsync(context.User);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed)
        {
            return null;
        }

        return new WorkspaceOwnershipTransferActor(
            user.Id, sessionId);
    }
}
