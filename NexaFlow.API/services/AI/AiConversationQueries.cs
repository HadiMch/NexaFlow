using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.AI;

internal static class AiConversationQueries
{
    internal static IQueryable<AiConversation> Authorized(
        AppDbContext db,
        AiConversationScope scope)
    {
        return db.AiConversations.Where(conversation =>
            conversation.UserId == scope.UserId &&
            conversation.WorkspaceId == scope.WorkspaceId &&
            conversation.User.IsActive &&
            conversation.Workspace.LifecycleStatus ==
                WorkspaceLifecycleStatus.Active &&
            db.WorkspaceMemberships.Any(membership =>
                membership.UserId == scope.UserId &&
                membership.WorkspaceId == scope.WorkspaceId &&
                (membership.Role == WorkspaceRole.Member ||
                 membership.Role == WorkspaceRole.Admin ||
                 membership.Role == WorkspaceRole.Owner)));
    }

    internal static IQueryable<AiConversation> ReadOnly(
        AppDbContext db,
        AiConversationScope scope)
    {
        return Authorized(db, scope).AsNoTracking();
    }
}
