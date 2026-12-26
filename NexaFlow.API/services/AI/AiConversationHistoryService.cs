using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationHistoryService(
    AppDbContext db,
    AiConversationMessageMapper mapper)
{
    private const int MaximumHistoryMessages = 10;
    private const int MaximumHistoryCharacters = 16000;

    public async Task<IReadOnlyList<ChatHistoryMessageDto>> ReadAsync(
        AiConversationScope scope,
        Guid conversationId,
        CancellationToken cancellationToken = default,
        bool includeBusinessContext = false)
    {
        var messages = await AiConversationQueries
            .ReadOnly(db, scope)
            .Where(conversation =>
                conversation.Id == conversationId)
            .SelectMany(conversation => conversation.Messages)
            .OrderByDescending(message => message.Sequence)
            .Take(MaximumHistoryMessages)
            .ToListAsync(cancellationToken);

        var result = new List<ChatHistoryMessageDto>();
        var characters = 0;

        for (var index = 0;
            index + 1 < messages.Count;
            index += 2)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var assistant = messages[index];
            var user = messages[index + 1];

            if (assistant.Role != "assistant" ||
                user.Role != "user" ||
                assistant.Sequence - user.Sequence != 1 ||
                assistant.RequestId != user.RequestId ||
                assistant.BusinessContextRequested !=
                    user.BusinessContextRequested)
            {
                break;
            }

            if (!AiConversationHistoryPrivacyPolicy.CanInclude(
                    assistant, includeBusinessContext) ||
                !AiConversationHistoryPrivacyPolicy.CanInclude(
                    user, includeBusinessContext))
            {
                continue;
            }

            var assistantMessage = mapper.Map(scope, assistant);
            var userMessage = mapper.Map(scope, user);

            var pairLength =
                assistantMessage.Content.Length +
                userMessage.Content.Length;

            if (characters + pairLength >
                MaximumHistoryCharacters)
            {
                break;
            }

            result.Add(new ChatHistoryMessageDto
            {
                Role = assistantMessage.Role,
                Content = assistantMessage.Content
            });

            result.Add(new ChatHistoryMessageDto
            {
                Role = userMessage.Role,
                Content = userMessage.Content
            });

            characters += pairLength;
        }

        result.Reverse();

        return result;
    }
}
