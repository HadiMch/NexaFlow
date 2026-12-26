using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

internal sealed class AiConversationGenerationLeaseValidator(
    AppDbContext db,
    TimeProvider timeProvider)
{
    internal async Task<bool> IsCurrentAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid requestId,
        Guid leaseId,
        CancellationToken ct)
    {
        if (conversationId == Guid.Empty ||
            requestId == Guid.Empty ||
            leaseId == Guid.Empty)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await db.AiConversationGenerationClaims
            .AsNoTracking()
            .AnyAsync(claim =>
                claim.ConversationId == conversationId &&
                claim.RequestId == requestId &&
                claim.LeaseId == leaseId &&
                claim.ExpiresAt > now &&
                claim.Conversation.UserId == scope.UserId &&
                claim.Conversation.WorkspaceId == scope.WorkspaceId,
                ct);
    }
}
