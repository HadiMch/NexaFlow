using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class AccountSecurityNotificationOptionsValidatorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void InvalidBatchSize_IsRejected(
        int batchSize)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                BatchSize = batchSize
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(366)]
    public void InvalidDeliveredRetention_IsRejected(
        int days)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                DeliveredRetentionDays = days
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(366)]
    public void InvalidFailedRetention_IsRejected(
        int days)
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                FailedRetentionDays = days
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void MinimumSupportedValues_AreAccepted()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                PollingIntervalSeconds = 1,
                MaxAttempts = 1,
                InitialRetryDelaySeconds = 5,
                MaxRetryDelaySeconds = 5,
                LeaseDurationSeconds = 30,
                BatchSize = 1,
                DeliveredRetentionDays = 1,
                FailedRetentionDays = 1
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void MaximumSupportedValues_AreAccepted()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                PollingIntervalSeconds = 300,
                MaxAttempts = 10,
                InitialRetryDelaySeconds = 3600,
                MaxRetryDelaySeconds = 86400,
                LeaseDurationSeconds = 1800,
                BatchSize = 100,
                DeliveredRetentionDays = 365,
                FailedRetentionDays = 365
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void MultipleInvalidSettings_ReturnMultipleErrors()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                PollingIntervalSeconds = 0,
                MaxAttempts = 0,
                BatchSize = 0,
                DeliveredRetentionDays = 0,
                FailedRetentionDays = 0
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);

        Assert.Equal(
            5,
            result.Failures!.Count());
    }

    [Fact]
    public void DisabledNotifications_StillValidateNumericSettings()
    {
        var options =
            new AccountSecurityNotificationOptions
            {
                Enabled = false,
                MaxAttempts = -1
            };

        var result = CreateValidator()
            .Validate(null, options);

        Assert.True(result.Failed);
    }

    private static AccountSecurityNotificationOptionsValidator
        CreateValidator(
            bool emailEnabled = false,
            int timeoutSeconds = 30)
    {
        var emailOptions =
            Microsoft.Extensions.Options.Options.Create(
                new EmailOptions
                {
                    Enabled = emailEnabled,
                    TimeoutSeconds = timeoutSeconds
                });

        return new AccountSecurityNotificationOptionsValidator(
            emailOptions);
    }
}
