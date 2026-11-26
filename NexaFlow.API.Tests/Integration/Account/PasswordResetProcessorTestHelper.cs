using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordResetProcessorTestHelper
{
    internal static async Task<PasswordResetProcessingResult> ProcessAsync(
        AuthenticationTestFixture fixture,
        string email,
        DateTimeOffset? submittedAt = null,
        CancellationToken cancellationToken = default)
    {
        using var scope = fixture.CreateIndependentScope();

        var processor = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestProcessor>();

        return await processor.ProcessAsync(
            new PasswordResetQueueItem(
                email,
                submittedAt ?? DateTimeOffset.UtcNow),
            cancellationToken);
    }
}
