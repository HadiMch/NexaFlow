using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationMessageMapper(
    AiConversationContentProtector protector)
{
    public AiConversationMessageDto Map(
        AiConversationScope scope,
        AiConversationMessage message)
    {
        var content = protector.Unprotect(
            scope,
            message.ConversationId,
            message.Id,
            message.Content);

        return new AiConversationMessageDto(
            message.Id,
            message.Sequence,
            message.Role,
            content,
            message.Model,
            message.CreatedAt);
    }
}
