using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationFactoryTests
{
    private readonly AccountRegistrationTokenService tokens =
        new(new AccountVerificationTokenService());

    private static readonly DateTimeOffset Now =
        new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ValidAccount_CreatesBoundVerificationRequest()
    {
        var user = CreateUser();
        var token = tokens.GenerateToken();

        var request = CreateFactory().Create(
            user, " Initial Workspace ", token);

        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.Equal(user.Id, request.UserId);
        Assert.Equal(user.Email, request.Email);
        Assert.Equal(user.NormalizedEmail, request.NormalizedEmail);
        Assert.Equal(user.SecurityStamp, request.SecurityStamp);
        Assert.Equal("Initial Workspace", request.WorkspaceName);
        Assert.True(tokens.MatchesToken(token, request.TokenHash));
        Assert.NotEqual(token, request.TokenHash);
        Assert.Equal(Now.UtcDateTime, request.CreatedAt);
        Assert.Equal(Now.AddMinutes(30).UtcDateTime, request.ExpiresAt);
        Assert.Null(request.ConsumedAt);
        Assert.Null(request.CancelledAt);
        Assert.NotEqual(Guid.Empty, request.ConcurrencyStamp);
    }

    [Theory]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("missing-id")]
    [InlineData("missing-email")]
    [InlineData("missing-normalized-email")]
    [InlineData("missing-stamp")]
    [InlineData("missing-password")]
    public void IneligibleAccount_IsRejected(string scenario)
    {
        var user = CreateUser();

        switch (scenario)
        {
            case "confirmed":
                user.EmailConfirmed = true;
                break;
            case "inactive":
                user.IsActive = false;
                break;
            case "missing-id":
                user.Id = "";
                break;
            case "missing-email":
                user.Email = null;
                break;
            case "missing-normalized-email":
                user.NormalizedEmail = null;
                break;
            case "missing-stamp":
                user.SecurityStamp = null;
                break;
            case "missing-password":
                user.PasswordHash = null;
                break;
        }

        Assert.Throws<InvalidOperationException>(() =>
            CreateFactory().Create(
                user, "Workspace", tokens.GenerateToken()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Workspace\nName")]
    public void InvalidWorkspaceName_IsRejected(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                CreateUser(), name, tokens.GenerateToken()));
    }

    [Fact]
    public void InvalidToken_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                CreateUser(), "Workspace", "invalid"));
    }

    [Fact]
    public void ConfiguredExpiration_IsUsed()
    {
        var request = CreateFactory(60).Create(
            CreateUser(), "Workspace", tokens.GenerateToken());

        Assert.Equal(
            Now.AddMinutes(60).UtcDateTime,
            request.ExpiresAt);
    }

    private PendingAccountRegistrationFactory CreateFactory(
        int expiration = 30)
    {
        return new PendingAccountRegistrationFactory(
            tokens,
            Microsoft.Extensions.Options.Options.Create(new AccountRegistrationOptions
            {
                VerificationExpirationMinutes = expiration
            }),
            new FixedClock());
    }

    private static ApplicationUser CreateUser()
    {
        return new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "registration@example.com",
            NormalizedEmail = "REGISTRATION@EXAMPLE.COM",
            SecurityStamp = Guid.NewGuid().ToString(),
            PasswordHash = "test-password-hash",
            EmailConfirmed = false,
            IsActive = true
        };
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
