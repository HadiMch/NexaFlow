using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationKeyOptionsTests
{
    private readonly WorkspaceInvitationKeyOptionsValidator
        validator = new();

    private static WorkspaceInvitationKeyOptions ValidOptions()
    {
        return new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = Path.GetFullPath("invitation-keys"),
            CertificatePath = Path.GetFullPath("certificate.pfx"),
            CertificatePassword = "SyntheticTestPassword"
        };
    }

    [Fact]
    public void UnconfiguredOptions_AreStructurallyValid()
    {
        Assert.True(
            validator.Validate(
                null,
                new WorkspaceInvitationKeyOptions()).Succeeded);
    }

    [Fact]
    public void CompleteAbsoluteConfiguration_IsValid()
    {
        Assert.True(
            validator.Validate(null, ValidOptions()).Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative-keys")]
    [InlineData("invalid\npath")]
    [InlineData("invalid\tpath")]
    public void InvalidKeyDirectory_IsRejected(string directory)
    {
        var options = ValidOptions();
        options.KeyDirectory = directory;

        Assert.True(
            validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative.pfx")]
    [InlineData("invalid\ncertificate.pfx")]
    [InlineData("invalid\tcertificate.pfx")]
    public void InvalidCertificatePath_IsRejected(string path)
    {
        var options = ValidOptions();
        options.CertificatePath = path;

        Assert.True(
            validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingCertificatePassword_IsRejected(
        string? password)
    {
        var options = ValidOptions();
        options.CertificatePassword = password;

        Assert.True(
            validator.Validate(null, options).Failed);
    }

    [Fact]
    public void ValidationErrors_DoNotExposePassword()
    {
        var options = ValidOptions();
        options.KeyDirectory = "relative-path";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);

        Assert.DoesNotContain(
            options.CertificatePassword!,
            string.Join(" ", result.Failures!));
    }
}
