using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationWorkerRegistrationTests
{
    [Fact]
    public async Task Worker_IsRegisteredExactlyOnce()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        Assert.Single(
            scope.ServiceProvider
                .GetServices<IHostedService>()
                .OfType<AccountSecurityNotificationWorker>());
    }

    [Fact]
    public async Task TestEnvironment_DisablesNotificationDelivery()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var settings = scope.ServiceProvider
            .GetRequiredService<
                IOptions<AccountSecurityNotificationOptions>>()
            .Value;

        Assert.False(settings.Enabled);
    }

    [Fact]
    public async Task DisabledHostedWorker_CompletesWithoutPolling()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var worker = Assert.Single(
            scope.ServiceProvider
                .GetServices<IHostedService>()
                .OfType<AccountSecurityNotificationWorker>());

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(
            TimeSpan.FromSeconds(5));

        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
        Assert.Empty(fixture.EmailSender.Messages);
    }
}
