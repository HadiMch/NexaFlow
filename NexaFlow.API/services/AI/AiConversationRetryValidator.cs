using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

internal static class AiConversationRetryValidator
{
    internal static bool Matches(
        AiConversationTurnDto completed,
        string question)
    {
        var normalized =
            AiConversationMessageValidator.NormalizeUserMessage(
                question);

        return normalized is not null &&
            completed.UserMessage.Role == "user" &&
            string.Equals(
                completed.UserMessage.Content,
                normalized,
                StringComparison.Ordinal);
    }
}
