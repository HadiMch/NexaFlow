using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordSecurityNotificationMessageTests
{
    private readonly AccountSecurityNotificationMessageFactory
        _factory = new();

    [Theory]
    [InlineData(
        AccountSecurityNotificationType.PasswordChanged,
        "Your password has been changed")]
    [InlineData(
        AccountSecurityNotificationType.PasswordReset,
        "Your password has been reset")]
    public void Message_UsesExpectedSubjectAndRecipient(
        AccountSecurityNotificationType type,
        string title)
    {
        var notification = CreateNotification(type);

        var message = _factory.Create(notification);

        Assert.Equal(
            notification.RecipientEmail,
            message.ToAddress);

        Assert.Equal($"NexaFlow - {title}", message.Subject);
        Assert.Contains(title, message.HtmlBody!);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordReset)]
    public void Message_ContainsSecurityInstructions(
        AccountSecurityNotificationType type)
    {
        var message = _factory.Create(
            CreateNotification(type));

        Assert.Contains(
            "have been invalidated",
            message.TextBody);

        Assert.Contains(
            "did not authorize",
            message.TextBody);

        Assert.Contains(
            "official support channel",
            message.TextBody);

        Assert.Contains(
            "no further action is required",
            message.TextBody);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordReset)]
    public void Message_DoesNotExposeInternalIdentifiers(
        AccountSecurityNotificationType type)
    {
        var notification = CreateNotification(type);

        var message = _factory.Create(notification);

        var content = message.Subject +
            message.TextBody +
            message.HtmlBody;

        Assert.DoesNotContain(
            notification.UserId, content);

        Assert.DoesNotContain(
            notification.Id.ToString(), content);

        Assert.DoesNotContain(
            notification.EventId.ToString(), content);

        Assert.DoesNotContain(
            notification.RecipientEmail, content);

        Assert.DoesNotContain("https://", content);
        Assert.DoesNotContain("token=", content);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationType.PasswordChanged)]
    [InlineData(AccountSecurityNotificationType.PasswordReset)]
    public void InvalidRecipient_IsRejected(
        AccountSecurityNotificationType type)
    {
        var notification = CreateNotification(type);

        notification.RecipientEmail =
            "user@example.com\r\nBcc: attacker@example.com";

        Assert.Throws<ArgumentException>(
            () => _factory.Create(notification));
    }

    [Fact]
    public void PasswordEvents_ProduceDifferentMessages()
    {
        var changed = _factory.Create(CreateNotification(
            AccountSecurityNotificationType.PasswordChanged));

        var reset = _factory.Create(CreateNotification(
            AccountSecurityNotificationType.PasswordReset));

        Assert.NotEqual(changed.Subject, reset.Subject);
        Assert.NotEqual(changed.TextBody, reset.TextBody);
        Assert.NotEqual(changed.HtmlBody, reset.HtmlBody);
    }

    private static AccountSecurityNotification CreateNotification(
        AccountSecurityNotificationType type)
    {
        return new AccountSecurityNotification
        {
            Id = Guid.NewGuid(),
            EventId = Guid.NewGuid(),
            UserId = $"synthetic-{Guid.NewGuid():N}",
            RecipientEmail = "security@example.com",
            Type = type
        };
    }
}
