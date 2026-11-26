using System.Net;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class PasswordResetEmailMessageFactoryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@example.com\r\nBcc: attacker@example.com")]
    public void InvalidRecipient_IsRejected(string? recipient)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                recipient!,
                Guid.NewGuid(),
                Token));
    }

    [Fact]
    public void EmptyRequestId_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Recipient,
                Guid.Empty,
                Token));
    }

    [Fact]
    public void InvalidToken_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Recipient,
                Guid.NewGuid(),
                ""));
    }
}
