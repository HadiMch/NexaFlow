using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.SecurityActivity;

public sealed class AccountSecurityEventValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public async Task Writer_RejectsInvalidAccountIdentifier(
        string userId)
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.ThrowsAny<ArgumentException>(() =>
            writer.Add(
                userId,
                AccountSecurityEventType.SignInSucceeded));
    }

    [Fact]
    public async Task Writer_RejectsOversizedAccountIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.Throws<ArgumentException>(() =>
            writer.Add(
                new string('x', 451),
                AccountSecurityEventType.SignInSucceeded));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task Writer_RejectsUndefinedEventType(int type)
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            writer.Add(
                "test-account",
                (AccountSecurityEventType)type));
    }

    [Fact]
    public async Task Writer_RejectsEmptySessionIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.Throws<ArgumentException>(() =>
            writer.Add(
                "test-account",
                AccountSecurityEventType.SignedOut,
                Guid.Empty));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    public async Task Writer_RejectsInvalidBulkRevocationCount(
        int? count)
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            writer.Add(
                "test-account",
                AccountSecurityEventType.OtherSessionsRevoked,
                affectedSessionCount: count));
    }

    [Fact]
    public async Task Writer_RejectsUnexpectedAffectedSessionCount()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var scope = fixture.CreateIndependentScope();

        var writer = scope.ServiceProvider
            .GetRequiredService<AccountSecurityEventWriter>();

        Assert.Throws<ArgumentException>(() =>
            writer.Add(
                "test-account",
                AccountSecurityEventType.PasswordChanged,
                affectedSessionCount: 1));
    }
}
