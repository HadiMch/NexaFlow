namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountPasskeyRevocationConcurrencyInterceptor
        PasskeyRevocationConcurrency
    { get; } = new();
}