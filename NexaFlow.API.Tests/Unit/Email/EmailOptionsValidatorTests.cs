using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class EmailOptionsValidatorTests
{
    private readonly EmailOptionsValidator validator = new();

    [Fact]
    public void DisabledEmail_AllowsEmptyConfiguration()
    {
        var options = new EmailOptions
        {
            Enabled = false
        };

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(465)]
    [InlineData(587)]
    public void ValidSecureConfiguration_IsAccepted(int port)
    {
        var options = CreateValidOptions();

        options.Port = port;

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(2525)]
    [InlineData(0)]
    [InlineData(65536)]
    public void UnsupportedSmtpPort_IsRejected(int port)
    {
        var options = CreateValidOptions();

        options.Port = port;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("https://smtp.example.com")]
    [InlineData("invalid host")]
    public void InvalidSmtpHost_IsRejected(string host)
    {
        var options = CreateValidOptions();

        options.Host = host;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void MissingUsername_IsRejected()
    {
        var options = CreateValidOptions();

        options.Username = "";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void MissingPassword_IsRejected()
    {
        var options = CreateValidOptions();

        options.Password = "";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("sender@example.com\r\n")]
    public void InvalidSenderAddress_IsRejected(string address)
    {
        var options = CreateValidOptions();

        options.FromAddress = address;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("NexaFlow\r\n")]
    public void InvalidSenderName_IsRejected(string name)
    {
        var options = CreateValidOptions();

        options.FromName = name;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(30, true)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void TimeoutBoundaries_AreEnforced(
        int seconds,
        bool expected)
    {
        var options = CreateValidOptions();

        options.TimeoutSeconds = seconds;

        var result = validator.Validate(null, options);

        Assert.Equal(expected, result.Succeeded);
    }

    [Fact]
    public void ValidationErrors_DoNotExposeCredentials()
    {
        var options = CreateValidOptions();

        options.Host = "";
        options.Password = "SensitiveTestCredential";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);

        Assert.All(result.Failures!, failure =>
        {
            Assert.DoesNotContain(options.Password, failure);
            Assert.DoesNotContain(options.Username, failure);
        });
    }

    [Fact]
    public void OversizedSmtpHost_IsRejected()
    {
        var options = CreateValidOptions();

        options.Host = new string('a', 256);

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void SmtpHostWithControlCharacters_IsRejected()
    {
        var options = CreateValidOptions();

        options.Host = "smtp.example.com\r\n";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void OversizedUsername_IsRejected()
    {
        var options = CreateValidOptions();

        options.Username = new string('a', 256);

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void UsernameWithControlCharacters_IsRejected()
    {
        var options = CreateValidOptions();

        options.Username = "sender@example.com\r\n";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void OversizedSenderName_IsRejected()
    {
        var options = CreateValidOptions();

        options.FromName = new string('a', 101);

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    private static EmailOptions CreateValidOptions()
    {
        return new EmailOptions
        {
            Enabled = true,
            Host = "smtp.example.com",
            Port = 587,
            Username = "sender@example.com",
            Password = "TestOnlyCredential",
            FromAddress = "sender@example.com",
            FromName = "NexaFlow",
            TimeoutSeconds = 30
        };
    }
}