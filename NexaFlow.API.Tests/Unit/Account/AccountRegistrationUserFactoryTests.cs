using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationUserFactoryTests
{
    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static AccountRegistrationUserFactory CreateFactory()
    {
        return new AccountRegistrationUserFactory(
            new FixedClock());
    }

    [Fact]
    public void NewAccount_HasSecureInitialState()
    {
        var user = CreateFactory().Create(
            "user@example.com",
            "Test User");

        Assert.Equal("Test User", user.DisplayName);
        Assert.False(user.EmailConfirmed);
        Assert.True(user.IsActive);
        Assert.True(user.LockoutEnabled);
        Assert.False(user.TwoFactorEnabled);

        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEnd);
        Assert.Null(user.LastLoginAt);
        Assert.Null(user.PasswordHash);

        Assert.Equal(Now.UtcDateTime, user.CreatedAt);
        Assert.True(Guid.TryParse(user.Id, out var id));
        Assert.NotEqual(Guid.Empty, id);
    }

    [Fact]
    public void EmailAndUsername_AreConsistent()
    {
        var user = CreateFactory().Create(
            "  User@example.com  ",
            "  Test User  ");

        Assert.Equal("Test User", user.DisplayName);

        Assert.Equal("User@example.com", user.Email);
        Assert.Equal(user.Email, user.UserName);
    }

    [Fact]
    public void IndependentAccounts_ReceiveUniqueIdentifiers()
    {
        var factory = CreateFactory();

        var first = factory.Create("first@example.com", "First User");
        var second = factory.Create("second@example.com", "Second User");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    [InlineData("user @example.com")]
    [InlineData("user@example.com\r\nBcc: other@example.com")]
    public void InvalidEmail_IsRejected(string? email)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(email!, "Test User"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Invalid\nName")]
    public void InvalidDisplayName_IsRejected(string? displayName)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create("user@example.com", displayName!));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
