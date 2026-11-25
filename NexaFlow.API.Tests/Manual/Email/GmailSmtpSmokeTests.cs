using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Manual.Email;

public sealed class GmailSmtpSmokeTests
{
    [Fact]
    [Trait("Category", "Manual")]
    public async Task GmailSmtp_DeliversEmail_WhenExplicitlyEnabled()
    {
        if (Environment.GetEnvironmentVariable(
            "NEXAFLOW_RUN_SMTP_SMOKE_TEST") != "1")
        {
            return;
        }

        var recipient = Environment.GetEnvironmentVariable(
            "NEXAFLOW_SMTP_TEST_RECIPIENT");

        Assert.True(
            EmailAddressValidator.IsValid(recipient),
            "A valid test recipient is required.");

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .Build();

        var options = configuration
            .GetSection(EmailOptions.SectionName)
            .Get<EmailOptions>();

        Assert.NotNull(options);

        var validation = new EmailOptionsValidator()
            .Validate(null, options);

        Assert.True(
            validation.Succeeded,
            "SMTP configuration validation failed.");

        Assert.True(options.Enabled);
        Assert.Equal("smtp.gmail.com", options.Host);
        Assert.Equal(587, options.Port);

        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Warning);
        });

        var sender = new SmtpEmailSender(
            Microsoft.Extensions.Options.Options.Create(options),
            loggerFactory.CreateLogger<SmtpEmailSender>());

        var message = new EmailMessage(
            recipient!,
            "NexaFlow - Secure SMTP Verification",
            """
            NexaFlow SMTP verification completed successfully.

            This message was transmitted using authenticated
            SMTP with mandatory TLS encryption.

            NexaFlow Account Security
            """,
            """
            <h2>NexaFlow SMTP Verification</h2>
            <p>Your SMTP verification completed successfully.</p>
            <p>This message was transmitted using authenticated
            SMTP with mandatory TLS encryption.</p>
            <p><strong>NexaFlow Account Security</strong></p>
            """);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(60));

        await sender.SendAsync(
            message,
            timeout.Token);
    }
}