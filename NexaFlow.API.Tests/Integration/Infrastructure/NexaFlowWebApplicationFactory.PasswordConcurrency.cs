namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountPasswordConcurrencyInterceptor
        PasswordConcurrency
    { get; } = new();
}
