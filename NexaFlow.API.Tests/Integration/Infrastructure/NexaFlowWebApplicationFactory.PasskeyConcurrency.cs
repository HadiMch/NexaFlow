namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountPasskeyEnrollmentConcurrencyInterceptor
        PasskeyEnrollmentConcurrency
    { get; } = new();
}