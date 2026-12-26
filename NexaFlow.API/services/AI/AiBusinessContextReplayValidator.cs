namespace NexaFlow.API.Services.AI;

internal static class AiBusinessContextReplayValidator
{
    internal static bool Matches(
        bool? userMessageContext,
        bool? assistantMessageContext,
        bool? requestedContext)
    {
        return requestedContext.HasValue &&
            userMessageContext == requestedContext &&
            assistantMessageContext == requestedContext;
    }
}
