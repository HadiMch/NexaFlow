namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    public AccountSecurityNotificationFailureInterceptor
        NotificationFailure
    { get; } = new();
}
