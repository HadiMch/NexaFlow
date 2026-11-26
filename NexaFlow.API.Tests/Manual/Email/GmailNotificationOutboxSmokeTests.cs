using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Integration.Account;

namespace NexaFlow.API.Tests.Manual.Email;

[Collection("AccountSecurityNotificationQueue")]
public sealed class GmailNotificationOutboxSmokeTests
{
    [Fact]
    [Trait("Category", "Manual")]
    public async Task NotificationOutbox_DeliversThroughGmail()
    {
        Assert.True(
            Environment.GetEnvironmentVariable(
                "NEXAFLOW_RUN_OUTBOX_SMOKE_TEST") == "1",
            "Explicit SMTP outbox test activation is required.");

        var recipient = Environment.GetEnvironmentVariable(
            "NEXAFLOW_SMTP_TEST_RECIPIENT");

        Assert.True(
            EmailAddressValidator.IsValid(recipient),
            "A valid controlled recipient is required.");

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .Build();

        var emailOptions = configuration
            .GetSection(EmailOptions.SectionName)
            .Get<EmailOptions>();

        Assert.NotNull(emailOptions);

        Assert.True(
            new EmailOptionsValidator()
                .Validate(null, emailOptions).Succeeded,
            "SMTP configuration validation failed.");

        Assert.True(emailOptions.Enabled);
        Assert.Equal("smtp.gmail.com", emailOptions.Host);
        Assert.Equal(587, emailOptions.Port);

        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.Fixture.AssertDatabaseReadyAsync();
        await test.EnsureQueueIsolatedAsync();

        var clock = new FixedClock(new DateTimeOffset(
            AccountSecurityNotificationClaimTestHelper.Now));

        test.Settings.LeaseDurationSeconds =
            Math.Max(180, emailOptions.TimeoutSeconds + 60);

        var db = test.Fixture.Db;

        var request = new PendingEmailChange
        {
            Id = Guid.NewGuid(),
            UserId = $"manual-outbox-{Guid.NewGuid():N}",
            OriginalEmail = recipient!,
            NewEmail = "synthetic-new-address@example.com"
        };

        var smtp = new SmtpEmailSender(
            Microsoft.Extensions.Options.Options.Create(emailOptions),
            NullLogger<SmtpEmailSender>.Instance);

        var sender = new ControlledSender(smtp, recipient!);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(emailOptions.TimeoutSeconds + 60));

        try
        {
            Guid notificationId;

            await using (var transaction =
                await db.Database.BeginTransactionAsync(timeout.Token))
            {
                var writer =
                    new AccountSecurityNotificationOutboxWriter(
                        db, clock);

                notificationId =
                    await writer.EnqueueEmailChangedAsync(
                        request, timeout.Token);

                await transaction.CommitAsync(timeout.Token);
            }

            db.ChangeTracker.Clear();

            var now =
                AccountSecurityNotificationClaimTestHelper.Now;

            Assert.False(
                await db.AccountSecurityNotifications.AnyAsync(
                    item =>
                        item.Id != notificationId &&
                        item.Status ==
                            AccountSecurityNotificationStatus.Pending &&
                        item.NextAttemptAt <= now,
                    timeout.Token),
                "An unrelated due notification exists.");

            var processor =
                AccountSecurityNotificationProcessorTestHelper
                    .CreateProcessor(test, sender);

            var result = await processor.ProcessNextAsync(
                timeout.Token);

            Assert.Equal(
                AccountSecurityNotificationProcessingResult.Delivered,
                result);

            Assert.Equal(1, sender.SuccessfulDeliveries);

            var stored = await test.ReloadAsync(notificationId);

            Assert.Equal(
                AccountSecurityNotificationStatus.Delivered,
                stored.Status);

            Assert.Equal(1, stored.AttemptCount);
            Assert.NotNull(stored.DeliveredAt);
            Assert.Null(stored.LeaseId);
            Assert.Null(stored.LeaseExpiresAt);
            Assert.Null(stored.FailedAt);

            Assert.Equal(
                AccountSecurityNotificationProcessingResult.NoNotification,
                await processor.ProcessNextAsync(timeout.Token));

            Assert.Equal(1, sender.SuccessfulDeliveries);
        }
        finally
        {
            db.ChangeTracker.Clear();

            await db.AccountSecurityNotifications
                .Where(item => item.UserId == request.UserId)
                .ExecuteDeleteAsync(CancellationToken.None);
        }
    }

    private sealed class ControlledSender(
        IEmailSender inner,
        string allowedRecipient) : IEmailSender
    {
        public int SuccessfulDeliveries { get; private set; }

        public async Task SendAsync(
            EmailMessage message,
            CancellationToken cancellationToken = default)
        {
            if (!string.Equals(
                    message.ToAddress,
                    allowedRecipient,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Unauthorized manual test recipient.");
            }

            if (SuccessfulDeliveries != 0)
            {
                throw new InvalidOperationException(
                    "Repeated manual SMTP delivery rejected.");
            }

            await inner.SendAsync(message, cancellationToken);

            SuccessfulDeliveries++;
        }
    }

    private sealed class FixedClock(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
