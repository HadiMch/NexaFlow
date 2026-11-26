using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationOptionsValidatorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(3601)]
    public void InvalidInitialRetryDelay_IsRejected(
        int seconds)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                InitialRetryDelaySeconds = seconds
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(86401)]
    public void InvalidMaximumRetryDelay_IsRejected(
        int seconds)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                MaxRetryDelaySeconds = seconds
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void MaximumRetryDelayBelowInitialDelay_IsRejected()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                InitialRetryDelaySeconds = 60,
                MaxRetryDelaySeconds = 30
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);

        Assert.Contains(
            result.Failures!,
            failure => failure.Contains(
                "shorter than the initial retry delay",
                StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    [InlineData(1801)]
    public void InvalidLeaseDuration_IsRejected(
        int seconds)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                LeaseDurationSeconds = seconds
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(30, 59)]
    [InlineData(60, 89)]
    [InlineData(120, 149)]
    public void LeaseWithoutSufficientSafetyMargin_IsRejected(
        int emailTimeout,
        int leaseDuration)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = true,
                LeaseDurationSeconds = leaseDuration
            };

        var result = CreateValidator(
            emailEnabled: true,
            timeoutSeconds: emailTimeout)
            .Validate(null, options);

        Assert.True(result.Failed);

        Assert.Contains(
            result.Failures!,
            failure => failure.Contains(
                "at least 30 seconds",
                StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(30, 60)]
    [InlineData(60, 90)]
    [InlineData(120, 150)]
    [InlineData(120, 180)]
    public void LeaseWithSufficientSafetyMargin_IsAccepted(
        int emailTimeout,
        int leaseDuration)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = true,
                LeaseDurationSeconds = leaseDuration
            };

        var result = CreateValidator(
            emailEnabled: true,
            timeoutSeconds: emailTimeout)
            .Validate(null, options);

        Assert.True(result.Succeeded);
    }
}
