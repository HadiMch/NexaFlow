namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountSessionConcurrencyInterceptor
        SessionConcurrency
    { get; } = new();
}
