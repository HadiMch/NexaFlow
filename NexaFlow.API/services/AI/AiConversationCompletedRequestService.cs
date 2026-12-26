using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationCompletedRequestService(
    AppDbContext db,
    AiConversationMessageMapper mapper,
    AiConversationTitleProtector titleProtector)
{
    public async Task<AiConversationTurnDto?> FindAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid requestId,
        CancellationToken cancellationToken = default,
        bool? businessContextRequested = null,
        bool requireContextMatch = false)
    {
        if (requestId == Guid.Empty)
        {
            return null;
        }

        var result = await AiConversationQueries
            .ReadOnly(db, scope)
            .Where(conversation =>
                conversation.Id == conversationId)
            .Select(conversation => new
            {
                conversation.Id,
                conversation.Title,
                conversation.UpdatedAt,
                Messages = conversation.Messages
                    .Where(message =>
                        message.RequestId == requestId)
                    .OrderBy(message => message.Sequence)
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (result is null ||
            result.Messages.Count != 2 ||
            result.Messages[0].Role != "user" ||
            result.Messages[1].Role != "assistant" ||
            result.Messages[1].Sequence -
                result.Messages[0].Sequence != 1)
        {
            return null;
        }

        if (requireContextMatch &&
            !AiBusinessContextReplayValidator.Matches(
                result.Messages[0].BusinessContextRequested,
                result.Messages[1].BusinessContextRequested,
                businessContextRequested))
        {
            return null;
        }

        return new AiConversationTurnDto(
            result.Id,
            mapper.Map(scope, result.Messages[0]),
            mapper.Map(scope, result.Messages[1]),
            titleProtector.Unprotect(scope, result.Id, result.Title),
            result.UpdatedAt);
    }
}
