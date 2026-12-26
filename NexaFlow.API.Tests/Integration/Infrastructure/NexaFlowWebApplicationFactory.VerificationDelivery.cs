namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public VerificationDeliveryConcurrencyInterceptor
        VerificationDeliveryConcurrency
    { get; } = new();
}
