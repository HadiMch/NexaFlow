using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AlreadyRegisteredNotificationTemplateTests
{
    [Fact]
    public void Template_UsesExpectedRecipientAndSubject()
    {
        const string recipient = "existing@example.com";

        var message =
            AlreadyRegisteredNotificationTemplate.Create(recipient);

        Assert.Equal(recipient, message.ToAddress);

        Assert.Equal(
            "NexaFlow - You already have an account",
            message.Subject);
    }

    [Fact]
    public void Template_DoesNotContainRecipientInSubject()
    {
        const string recipient = "private@example.com";

        var message =
            AlreadyRegisteredNotificationTemplate.Create(recipient);

        Assert.DoesNotContain(recipient, message.Subject);
    }
}