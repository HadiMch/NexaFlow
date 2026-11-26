using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetEligibilitySecurityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid-email")]
    [InlineData("account@example.com\r\n")]
    [InlineData("account\0@example.com")]
    public async Task InvalidEmail_IsNotEligible(string? email)
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(email));
    }

    [Fact]
    public async Task ExcessivelyLongEmail_IsNotEligible()
    {
        await using var fixture = new AuthenticationTestFixture();

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.Null(await service.FindEligibleAccountAsync(
            new string('a', 255) + "@example.com"));
    }

    [Fact]
    public async Task EligibilityCheck_DoesNotModifyAccountSecurity()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("reset-eligible-readonly");

        var passwordHash = user.PasswordHash;
        var securityStamp = user.SecurityStamp;
        var concurrencyStamp = user.ConcurrencyStamp;
        var failedAttempts = user.AccessFailedCount;

        var service = new PasswordResetEligibilityService(fixture.Users);

        Assert.NotNull(await service.FindEligibleAccountAsync(user.Email));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(passwordHash, stored.PasswordHash);
        Assert.Equal(securityStamp, stored.SecurityStamp);
        Assert.Equal(concurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(failedAttempts, stored.AccessFailedCount);
        Assert.True(stored.IsActive);
        Assert.True(stored.EmailConfirmed);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task CancelledOperation_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var service = new PasswordResetEligibilityService(fixture.Users);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.FindEligibleAccountAsync(
                "account@example.com",
                cancellation.Token));
    }
}
