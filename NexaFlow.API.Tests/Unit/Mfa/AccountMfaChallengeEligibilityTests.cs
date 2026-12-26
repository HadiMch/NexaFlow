using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Mfa;

public sealed class AccountMfaChallengeEligibilityTests
{
    private static readonly DateTime Now =
        DateTimeOffset.FromUnixTimeSeconds(100000).UtcDateTime;

    [Fact]
    public void ValidChallenge_IsEligible()
    {
        Assert.True(CreateService().IsEligible(
            CreateChallenge(), CreateAccount()));
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("disabled")]
    [InlineData("lockout-disabled")]
    [InlineData("missing-stamp")]
    [InlineData("changed-stamp")]
    [InlineData("different-account")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("attempt-limit")]
    [InlineData("negative-attempts")]
    public void InvalidChallenge_IsRejected(string state)
    {
        var account = CreateAccount();
        var challenge = CreateChallenge();

        switch (state)
        {
            case "inactive":
                account.IsActive = false;
                break;
            case "unconfirmed":
                account.EmailConfirmed = false;
                break;
            case "disabled":
                account.TwoFactorEnabled = false;
                break;
            case "lockout-disabled":
                account.LockoutEnabled = false;
                break;
            case "missing-stamp":
                account.SecurityStamp = null;
                break;
            case "changed-stamp":
                account.SecurityStamp = "changed";
                break;
            case "different-account":
                challenge.UserId = "another-account";
                break;
            case "consumed":
                challenge.ConsumedAt = Now;
                break;
            case "cancelled":
                challenge.CancelledAt = Now;
                break;
            case "expired":
                challenge.ExpiresAt = Now;
                break;
            case "future":
                challenge.CreatedAt = Now.AddSeconds(1);
                break;
            case "attempt-limit":
                challenge.FailedAttempts = 5;
                break;
            case "negative-attempts":
                challenge.FailedAttempts = -1;
                break;
        }

        Assert.False(CreateService().IsEligible(
            challenge, account));
    }

    [Fact]
    public void FourthFailedAttempt_RemainsEligible()
    {
        var challenge = CreateChallenge();

        challenge.FailedAttempts = 4;

        Assert.True(CreateService().IsEligible(
            challenge, CreateAccount()));
    }

    private static ApplicationUser CreateAccount() => new()
    {
        Id = "account-1",
        IsActive = true,
        EmailConfirmed = true,
        TwoFactorEnabled = true,
        LockoutEnabled = true,
        SecurityStamp = "security-stamp"
    };

    private static AccountMfaChallenge CreateChallenge() => new()
    {
        Id = Guid.NewGuid(),
        UserId = "account-1",
        SecurityStamp = "security-stamp",
        CreatedAt = Now.AddMinutes(-1),
        ExpiresAt = Now.AddMinutes(4)
    };

    private static AccountMfaChallengeEligibility CreateService() =>
        new(new FixedTimeProvider());

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() =>
            new(Now);
    }
}
