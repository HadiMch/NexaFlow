namespace NexaFlow.API.Services.AI;

public enum AiProviderStreamEventType
{
    Content = 1,
    Completed = 2
}

public sealed record AiProviderStreamEvent(
    AiProviderStreamEventType Type,
    string? Content = null,
    string? Model = null,
    string? FinishReason = null,
    int? PromptTokens = null,
    int? CompletionTokens = null);
