using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationKeyFailureTests
{
    [Fact]
    public void MissingConfiguration_FailsClosed()
    {
        var factory = new AiConversationKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(
                new AiConversationKeyOptions()));

        Assert.Throws<InvalidOperationException>(() =>
            factory.Create());
    }

    [Fact]
    public void MissingKeyDirectory_FailsClosed()
    {
        var missing = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N"));

        var factory = new AiConversationKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(
                new AiConversationKeyOptions
                {
                    KeyDirectory = missing,
                    CertificatePath = Path.Combine(
                        missing, "certificate.pfx"),
                    CertificatePassword = "test-password"
                }));

        Assert.Throws<InvalidOperationException>(() =>
            factory.Create());

        Assert.False(Directory.Exists(missing));
    }
}
