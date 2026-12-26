namespace NexaFlow.API.Services.AI;

public sealed class AiGenerationQuotaExceededException : Exception
{
    public AiGenerationQuotaExceededException()
        : base("The daily AI generation limit has been reached.")
    {
    }
}
