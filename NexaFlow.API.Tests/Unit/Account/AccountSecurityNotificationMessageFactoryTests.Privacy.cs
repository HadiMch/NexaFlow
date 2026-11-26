using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationMessageFactoryTests
{
    [Fact]
    public void EmailChangedNotification_DoesNotExposeInternalIdentifiers()
    {
        var notification = CreateNotification();

        var message = _factory.Create(notification);

        var content = string.Join(
            "\n",
            message.Subject,
            message.TextBody,
            message.HtmlBody);

        Assert.DoesNotContain(
            notification.Id.ToString(),
            content);

        Assert.DoesNotContain(
            notification.EventId.ToString(),
            content);

        Assert.DoesNotContain(
            notification.UserId,
            content);

        Assert.DoesNotContain(
            notification.ConcurrencyStamp.ToString(),
            content);

        Assert.DoesNotContain(
            notification.RecipientEmail,
            content);
    }

    [Fact]
    public void EmailChangedNotification_DoesNotContainVerificationLinks()
    {
        var message = _factory.Create(
            CreateNotification());

        var content = string.Join(
            "\n",
            message.Subject,
            message.TextBody,
            message.HtmlBody);

        Assert.DoesNotContain(
            "token=",
            content,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "requestId=",
            content,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "href=",
            content,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "https://",
            content,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "http://",
            content,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmailChangedNotification_DoesNotRenderUntrustedMetadata()
    {
        var notification = CreateNotification();

        notification.UserId =
            "<script>alert('injection')</script>";

        var message = _factory.Create(notification);

        Assert.DoesNotContain(
            notification.UserId,
            message.TextBody);

        Assert.DoesNotContain(
            notification.UserId,
            message.HtmlBody!);

        Assert.DoesNotContain(
            "<script",
            message.HtmlBody!,
            StringComparison.OrdinalIgnoreCase);
    }
}
