using NexaFlow.API.Models;

namespace NexaFlow.API.Services.AI;

internal static class AiConversationHistoryPrivacyPolicy
{
    internal static bool CanInclude(
        AiConversationMessage message,
        bool includeBusinessContext)
    {
        return includeBusinessContext ||
            message.BusinessContextRequested == false;
    }
}
