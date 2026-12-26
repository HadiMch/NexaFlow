using System.Security.Claims;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Services.AI;

public sealed record AiConversationScope(
    string UserId,
    Guid WorkspaceId);

public sealed class AiConversationScopeResolver(
    IHttpContextAccessor httpContextAccessor,
    WorkspaceRequestContext workspaceContext)
{
    public async Task<AiConversationScope> ResolveAsync(
        CancellationToken cancellationToken = default)
    {
        var context = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException(
                "No active HTTP request.");

        var userId = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (context.User.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(userId))
        {
            throw new BadHttpRequestException(
                "Authentication required.",
                StatusCodes.Status401Unauthorized);
        }

        var workspaceId =
            await workspaceContext.GetRequiredWorkspaceIdAsync(
                cancellationToken);

        return new AiConversationScope(userId, workspaceId);
    }
}
