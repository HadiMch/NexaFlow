namespace NexaFlow.API.Services.AI;

public sealed class AiProviderStreamException : Exception
{
    public AiProviderStreamException(string message)
        : base(message)
    {
    }
}
