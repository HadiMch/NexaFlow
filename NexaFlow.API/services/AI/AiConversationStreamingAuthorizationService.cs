using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationStreamingAuthorizationService(
    AppDbContext db)
{
    public Task<bool> IsAuthorizedAsync(
        AiConversationScope scope,
        Guid conversationId,
        CancellationToken ct = default)
    {
        return AiConversationQueries
            .Authorized(db, scope)
            .AsNoTracking()
            .AnyAsync(
                conversation =>
                    conversation.Id == conversationId,
                ct);
    }
}
