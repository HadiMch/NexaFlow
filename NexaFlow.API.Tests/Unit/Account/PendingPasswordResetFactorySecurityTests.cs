using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PendingPasswordResetFactorySecurityTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("missing-id")]
    [InlineData("long-id")]
    [InlineData("missing-email")]
    [InlineData("invalid-email")]
    public void InvalidAccount_IsRejected(string scenario)
    {
        var user = CreateUser();

        switch (scenario)
        {
            case "inactive":
                user.IsActive = false;
                break;

            case "unconfirmed":
                user.EmailConfirmed = false;
                break;

            case "missing-id":
                user.Id = "";
                break;

            case "long-id":
                user.Id = new string('A', 451);
                break;

            case "missing-email":
                user.Email = null;
                break;

            case "invalid-email":
                user.Email = "invalid-email";
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        Assert.Throws<ArgumentException>(
            () => CreateFactory().Create(user, "valid-token"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("token\r\ninjection")]
    [InlineData("token\0value")]
    public void InvalidToken_IsRejected(string? token)
    {
        Assert.Throws<ArgumentException>(
            () => CreateFactory().Create(CreateUser(), token!));
    }

    [Fact]
    public void ExcessivelyLongToken_IsRejected()
    {
        var token = new string(
            'A',
            AccountVerificationTokenService.MaxEncodedTokenLength + 1);

        Assert.Throws<ArgumentException>(
            () => CreateFactory().Create(CreateUser(), token));
    }

    [Fact]
    public void NullAccount_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => CreateFactory().Create(null!, "valid-token"));
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = "synthetic-account",
        Email = "recovery@example.com",
        EmailConfirmed = true,
        IsActive = true
    };

    private static PendingPasswordResetFactory CreateFactory() => new(
        new AccountVerificationTokenService(),
        Microsoft.Extensions.Options.Options.Create(new AccountSecurityOptions()),
        TimeProvider.System);
}
