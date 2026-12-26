namespace NexaFlow.API.Services.AI;

public sealed class AiProviderOutputLimitException : Exception
{
    public AiProviderOutputLimitException()
        : base("The response exceeded the provider output limit.")
    {
    }
}
