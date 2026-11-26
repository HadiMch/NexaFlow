using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetWorkerRegistrationTests
{
    [Fact]
    public async Task Queue_IsSharedAcrossScopes()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var first = fixture.CreateIndependentScope();
        using var second = fixture.CreateIndependentScope();

        Assert.Same(
            first.ServiceProvider
                .GetRequiredService<PasswordResetRequestQueue>(),
            second.ServiceProvider
                .GetRequiredService<PasswordResetRequestQueue>());
    }

    [Fact]
    public async Task ProcessorInterface_ResolvesSameScopedInstance()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var concrete = scope.ServiceProvider
            .GetRequiredService<PasswordResetRequestProcessor>();

        var abstraction = scope.ServiceProvider
            .GetRequiredService<IPasswordResetRequestProcessor>();

        Assert.Same(concrete, abstraction);
    }

    [Fact]
    public async Task Processors_AreIsolatedAcrossScopes()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var first = fixture.CreateIndependentScope();
        using var second = fixture.CreateIndependentScope();

        Assert.NotSame(
            first.ServiceProvider
                .GetRequiredService<IPasswordResetRequestProcessor>(),
            second.ServiceProvider
                .GetRequiredService<IPasswordResetRequestProcessor>());
    }

    [Fact]
    public async Task SubmissionServices_AreIsolatedAcrossScopes()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var first = fixture.CreateIndependentScope();
        using var second = fixture.CreateIndependentScope();

        Assert.NotSame(
            first.ServiceProvider
                .GetRequiredService<PasswordResetSubmissionService>(),
            second.ServiceProvider
                .GetRequiredService<PasswordResetSubmissionService>());
    }

    [Fact]
    public async Task RecoveryWorker_IsRegisteredExactlyOnce()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var workers = scope.ServiceProvider
            .GetServices<IHostedService>()
            .OfType<PasswordResetRequestWorker>();

        Assert.Single(workers);
    }

    [Fact]
    public async Task RecoveryWorker_IsDisabledInTestEnvironment()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var options = scope.ServiceProvider
            .GetRequiredService<IOptions<AccountSecurityOptions>>();

        Assert.False(options.Value.PasswordResetEnabled);

        var submission = scope.ServiceProvider
            .GetRequiredService<PasswordResetSubmissionService>();

        Assert.False(
            submission.TrySubmit("synthetic@example.com"));
    }
}
