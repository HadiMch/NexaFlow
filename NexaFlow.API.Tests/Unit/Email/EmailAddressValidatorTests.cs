using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class EmailAddressValidatorTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("user.name@example.com")]
    [InlineData("user+account@example.com")]
    [InlineData("user@sub.example.com")]
    [InlineData("USER@example.com")]
    public void ValidEmailAddress_IsAccepted(string address)
    {
        Assert.True(EmailAddressValidator.IsValid(address));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("User <user@example.com>")]
    [InlineData("<user@example.com>")]
    [InlineData("user@example.com, other@example.com")]
    [InlineData("user@example.com; other@example.com")]
    [InlineData("user@example.com\r\nBcc: other@example.com")]
    [InlineData(" user@example.com")]
    [InlineData("user@example.com ")]
    public void InvalidEmailAddress_IsRejected(string? address)
    {
        Assert.False(EmailAddressValidator.IsValid(address));
    }

    [Fact]
    public void OversizedEmailAddress_IsRejected()
    {
        var address = new string('a', 255) + "@example.com";

        Assert.False(EmailAddressValidator.IsValid(address));
    }
}