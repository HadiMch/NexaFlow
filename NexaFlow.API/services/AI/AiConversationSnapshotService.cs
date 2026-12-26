using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationSnapshotService(
    AppDbContext db,
    AiConversationHistoryService historyService)
{
    public async Task<AiConversationGenerationSnapshot?> ReadAsync(
        AiConversationScope scope,
        Guid conversationId,
        CancellationToken cancellationToken = default,
        bool includeBusinessContext = false)
    {
        var state = await AiConversationQueries
            .ReadOnly(db, scope)
            .Where(conversation =>
                conversation.Id == conversationId)
            .Select(conversation => new
            {
                conversation.Id,
                conversation.ConcurrencyStamp,
                LastSequence = conversation.Messages
                    .Select(message => (int?)message.Sequence)
                    .Max() ?? 0
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (state is null)
        {
            return null;
        }

        var history = await historyService.ReadAsync(
            scope,
            conversationId,
            cancellationToken, includeBusinessContext);

        var unchanged = await AiConversationQueries
            .ReadOnly(db, scope)
            .AnyAsync(conversation =>
                conversation.Id == conversationId &&
                conversation.ConcurrencyStamp ==
                    state.ConcurrencyStamp,
                cancellationToken);

        if (!unchanged)
        {
            return null;
        }

        return new AiConversationGenerationSnapshot(
            state.Id,
            state.ConcurrencyStamp,
            state.LastSequence,
            history);
    }
}
