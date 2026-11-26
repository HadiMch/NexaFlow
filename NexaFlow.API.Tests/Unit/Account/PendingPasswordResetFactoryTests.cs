using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PendingPasswordResetFactoryTests
{
    private const string Token = "SyntheticRecoveryToken+123/=";

    private static readonly DateTimeOffset Now =
        new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(5)]
    [InlineData(15)]
    [InlineData(30)]
    public void Create_UsesConfiguredExpiration(int minutes)
    {
        var factory = CreateFactory(minutes);
        var request = factory.Create(CreateUser(), Token);

        Assert.Equal(Now.UtcDateTime, request.CreatedAt);

        Assert.Equal(
            Now.UtcDateTime.AddMinutes(minutes),
            request.ExpiresAt);
    }

    [Fact]
    public void Create_BindsRequestToOriginalAccount()
    {
        var user = CreateUser();
        var request = CreateFactory().Create(user, Token);

        Assert.Equal(user.Id, request.UserId);
        Assert.Equal(user.Email, request.OriginalEmail);
    }

    [Fact]
    public void Create_StoresHashInsteadOfRawToken()
    {
        var request = CreateFactory().Create(CreateUser(), Token);

        var tokenService = new AccountVerificationTokenService();

        Assert.NotEqual(Token, request.TokenHash);
        Assert.Equal(64, request.TokenHash.Length);

        Assert.True(
            tokenService.MatchesHash(Token, request.TokenHash));

        Assert.False(
            tokenService.MatchesHash("different-token", request.TokenHash));
    }

    [Fact]
    public void Create_InitializesUnusedRequest()
    {
        var request = CreateFactory().Create(CreateUser(), Token);

        Assert.Null(request.ConsumedAt);
        Assert.Null(request.CancelledAt);
        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.NotEqual(Guid.Empty, request.ConcurrencyStamp);
    }

    [Fact]
    public void SeparateRequests_HaveIndependentIdentifiers()
    {
        var factory = CreateFactory();
        var user = CreateUser();

        var first = factory.Create(user, Token);
        var second = factory.Create(user, Token);

        Assert.NotEqual(first.Id, second.Id);

        Assert.NotEqual(
            first.ConcurrencyStamp,
            second.ConcurrencyStamp);
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = "synthetic-account",
        Email = "recovery@example.com",
        EmailConfirmed = true,
        IsActive = true
    };

    private static PendingPasswordResetFactory CreateFactory(
        int minutes = 15) => new(
            new AccountVerificationTokenService(),
            Microsoft.Extensions.Options.Options.Create(new AccountSecurityOptions
            {
                PasswordResetExpirationMinutes = minutes
            }),
            new FixedClock());

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
