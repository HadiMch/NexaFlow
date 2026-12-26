using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationKeyOptionsTests
{
    private readonly AiConversationKeyOptionsValidator validator =
        new();

    [Fact]
    public void DisabledUnconfiguredState_IsValid()
    {
        var result = validator.Validate(
            null,
            new AiConversationKeyOptions());

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void PartialConfiguration_IsRejected()
    {
        var result = validator.Validate(
            null,
            new AiConversationKeyOptions
            {
                KeyDirectory = "relative-directory"
            });

        Assert.True(result.Failed);
    }

    [Fact]
    public void RelativeCertificatePath_IsRejected()
    {
        var result = validator.Validate(
            null,
            new AiConversationKeyOptions
            {
                KeyDirectory = Path.GetTempPath(),
                CertificatePath = "certificate.pfx",
                CertificatePassword = "test-password"
            });

        Assert.True(result.Failed);
    }

    [Fact]
    public void AiEncryptionUsesDedicatedApplicationName()
    {
        Assert.Equal(
            "NexaFlow.AiConversations.v1",
            AiConversationKeyProviderFactory.ApplicationName);
    }
}
