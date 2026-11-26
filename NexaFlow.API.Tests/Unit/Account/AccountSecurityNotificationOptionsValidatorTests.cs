using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationOptionsValidatorTests
{
    [Fact]
    public void DefaultOptions_AreValid()
    {
        var options =
            new AccountSecurityNotificationOptions();

        var result = CreateValidator().Validate(
            null,
            options);

        Assert.True(result.Succeeded);
        Assert.False(options.Enabled);
    }

    [Fact]
    public void EnabledNotifications_WithEnabledEmail_AreValid()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = true
            };

        var result = CreateValidator(
            emailEnabled: true)
            .Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void EnabledNotifications_WithDisabledEmail_AreRejected()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = true
            };

        var result = CreateValidator(
            emailEnabled: false)
            .Validate(null, options);

        Assert.True(result.Failed);

        Assert.Contains(
            result.Failures!,
            failure => failure.Contains(
                "Email delivery must be enabled",
                StringComparison.Ordinal));
    }

    [Fact]
    public void DisabledNotifications_WithDisabledEmail_AreValid()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = false
            };

        var result = CreateValidator(
            emailEnabled: false)
            .Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(301)]
    public void InvalidPollingInterval_IsRejected(
        int seconds)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                PollingIntervalSeconds = seconds
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public void InvalidMaxAttempts_IsRejected(
        int attempts)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                MaxAttempts = attempts
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }
}
