using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationMessageFactoryTests
{
    private readonly AccountSecurityNotificationMessageFactory
        _factory = new();

    [Fact]
    public void EmailChangedNotification_UsesOriginalRecipient()
    {
        var notification = CreateNotification();

        var message = _factory.Create(notification);

        Assert.Equal(
            notification.RecipientEmail,
            message.ToAddress);
    }

    [Fact]
    public void EmailChangedNotification_UsesExpectedSubject()
    {
        var message = _factory.Create(
            CreateNotification());

        Assert.Equal(
            "NexaFlow - Your email address has been changed",
            message.Subject);
    }

    [Fact]
    public void EmailChangedNotification_ContainsPlainTextAndHtml()
    {
        var message = _factory.Create(
            CreateNotification());

        Assert.False(
            string.IsNullOrWhiteSpace(message.TextBody));

        Assert.False(
            string.IsNullOrWhiteSpace(message.HtmlBody));

        Assert.Contains(
            "successfully changed",
            message.TextBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "successfully",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "<html",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmailChangedNotification_ExplainsSessionRevocation()
    {
        var message = _factory.Create(
            CreateNotification());

        Assert.Contains(
            "authentication sessions",
            message.TextBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "authentication sessions",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "invalidated",
            message.TextBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "invalidated",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmailChangedNotification_ProvidesUnauthorizedChangeGuidance()
    {
        var message = _factory.Create(
            CreateNotification());

        Assert.Contains(
            "did not authorize",
            message.TextBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "Didn't authorize",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "NexaFlow support",
            message.TextBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "NexaFlow support",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);
    }
}
