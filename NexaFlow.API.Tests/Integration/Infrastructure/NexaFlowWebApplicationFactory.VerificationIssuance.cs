namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public VerificationIssuanceConcurrencyInterceptor
        VerificationIssuanceConcurrency
    { get; } = new();
}
