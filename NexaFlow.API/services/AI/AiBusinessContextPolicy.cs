namespace NexaFlow.API.Services.AI;

internal static class AiBusinessContextPolicy
{
    internal static bool ShouldInclude(
        bool serverEnabled,
        bool explicitlyRequested)
    {
        return serverEnabled && explicitlyRequested;
    }
}
