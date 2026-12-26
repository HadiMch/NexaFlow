namespace NexaFlow.API.Services.AI;

public sealed record AiProviderUsage(
    string? Model,
    int? PromptTokens,
    int? CompletionTokens);
