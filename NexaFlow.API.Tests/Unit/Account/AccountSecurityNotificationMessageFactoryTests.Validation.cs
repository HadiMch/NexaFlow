using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationMessageFactoryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-address")]
    [InlineData("user@")]
    [InlineData("Name <user@example.com>")]
    [InlineData("user@example.com\r\nBcc: attacker@example.com")]
    [InlineData("user@example.com\n")]
    public void InvalidRecipient_IsRejected(
        string? recipient)
    {
        var notification = CreateNotification();

        notification.RecipientEmail = recipient!;

        Assert.Throws<ArgumentException>(
            () => _factory.Create(notification));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public void UnsupportedNotificationType_IsRejected(
        int type)
    {
        var notification = CreateNotification();

        notification.Type =
            (AccountSecurityNotificationType)type;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _factory.Create(notification));
    }

    [Fact]
    public void NullNotification_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => _factory.Create(null!));
    }

    [Fact]
    public void DifferentRecipients_ProduceIdenticalMessageBodies()
    {
        var first = CreateNotification();

        var second = CreateNotification();

        var firstMessage = _factory.Create(first);

        var secondMessage = _factory.Create(second);

        Assert.NotEqual(
            firstMessage.ToAddress,
            secondMessage.ToAddress);

        Assert.Equal(
            firstMessage.Subject,
            secondMessage.Subject);

        Assert.Equal(
            firstMessage.TextBody,
            secondMessage.TextBody);

        Assert.Equal(
            firstMessage.HtmlBody,
            secondMessage.HtmlBody);
    }

    private static AccountSecurityNotification
        CreateNotification()
    {
        var now = DateTime.UtcNow;

        return new AccountSecurityNotification
        {
            UserId =
                $"user-{Guid.NewGuid():N}",

            EventId = Guid.NewGuid(),

            RecipientEmail =
                $"original-{Guid.NewGuid():N}@example.com",

            Type =
                AccountSecurityNotificationType.EmailChanged,

            Status =
                AccountSecurityNotificationStatus.Pending,

            CreatedAt = now,

            NextAttemptAt = now
        };
    }
}
