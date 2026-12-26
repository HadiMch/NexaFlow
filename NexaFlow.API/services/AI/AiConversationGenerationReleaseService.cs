using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationGenerationReleaseService(
    AppDbContext db)
{
    public async Task<bool> ReleaseAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid requestId,
        Guid leaseId,
        CancellationToken ct = default)
    {
        if (conversationId == Guid.Empty ||
            requestId == Guid.Empty ||
            leaseId == Guid.Empty)
        {
            return false;
        }

        var affected = await db.AiConversationGenerationClaims
            .Where(item =>
                item.ConversationId == conversationId &&
                item.RequestId == requestId &&
                item.LeaseId == leaseId &&
                item.Conversation.UserId == scope.UserId &&
                item.Conversation.WorkspaceId == scope.WorkspaceId)
            .ExecuteDeleteAsync(ct);

        return affected == 1;
    }
}
