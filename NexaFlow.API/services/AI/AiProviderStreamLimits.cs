namespace NexaFlow.API.Services.AI;

internal static class AiProviderStreamLimits
{
    public const int MaximumEventCharacters = 262144;

    public const int MaximumResponseCharacters = 65536;

    public const int MaximumModelCharacters = 160;

    public const int MaximumFinishReasonCharacters = 64;
}
