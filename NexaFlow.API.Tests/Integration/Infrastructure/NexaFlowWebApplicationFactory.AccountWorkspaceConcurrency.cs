namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountWorkspaceLifecycleConcurrencyInterceptor
        AccountWorkspaceLifecycleConcurrency
    { get; } = new();
}
