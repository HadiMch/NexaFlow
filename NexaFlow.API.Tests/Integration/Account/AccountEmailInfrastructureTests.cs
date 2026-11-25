using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers.Email;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailInfrastructureTests
{
    [Fact]
    public void IntegrationEnvironment_UsesControlledEmailSender()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var scope =
            factory.Services.CreateScope();

        var sender = scope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        Assert.IsType<TestEmailSender>(sender);

        Assert.Same(
            factory.EmailSender,
            sender);
    }

    [Fact]
    public void IntegrationEnvironment_DisablesRealEmailDelivery()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        var options = factory.Services
            .GetRequiredService<IOptions<EmailOptions>>()
            .Value;

        Assert.False(options.Enabled);
    }

    [Fact]
    public void IntegrationEnvironment_UsesTrustedFrontendOrigin()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        var options = factory.Services
            .GetRequiredService<
                IOptions<AccountSecurityOptions>>()
            .Value;

        Assert.Equal(
            "https://localhost:5173",
            options.FrontendBaseUrl);
    }

    [Fact]
    public void EmailChangeRequestService_CanBeResolved()
    {
        using var factory =
            new NexaFlowWebApplicationFactory();

        using var scope =
            factory.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<EmailChangeRequestService>();

        Assert.NotNull(service);
    }

    [Fact]
    public async Task TestEmailSender_CapturesMessageWithoutSmtp()
    {
        var sender = new TestEmailSender();

        var message = new EmailMessage(
            "recipient@example.com",
            "Test verification",
            "Synthetic verification message.");

        await sender.SendAsync(message);

        Assert.Same(
            message,
            Assert.Single(sender.Messages));
    }

    [Fact]
    public async Task TestEmailSender_CanSimulateDeliveryFailure()
    {
        var sender = new TestEmailSender
        {
            FailDelivery = true
        };

        var message = new EmailMessage(
            "recipient@example.com",
            "Test verification",
            "Synthetic verification message.");

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => sender.SendAsync(message));

        Assert.Empty(sender.Messages);
    }

    [Fact]
    public async Task TestEmailSender_CanSimulateCancellation()
    {
        var sender = new TestEmailSender
        {
            CancelDelivery = true
        };

        var message = new EmailMessage(
            "recipient@example.com",
            "Test verification",
            "Synthetic verification message.");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sender.SendAsync(message));

        Assert.Empty(sender.Messages);
    }
}