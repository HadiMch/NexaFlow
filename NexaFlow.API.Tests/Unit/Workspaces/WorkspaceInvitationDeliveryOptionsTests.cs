using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationDeliveryOptionsTests
{
    private static WorkspaceInvitationDeliveryOptionsValidator
        CreateValidator(bool emailEnabled = false)
    {
        return new WorkspaceInvitationDeliveryOptionsValidator(
            Microsoft.Extensions.Options.Options.Create(
                new EmailOptions
                {
                    Enabled = emailEnabled,
                    TimeoutSeconds = 60
                }));
    }

    [Fact]
    public void DefaultOptions_AreValidAndDisabled()
    {
        var options = new WorkspaceInvitationDeliveryOptions();

        Assert.False(options.Enabled);
        Assert.Equal(5, options.MaxAttempts);
        Assert.Equal(180, options.LeaseDurationSeconds);

        Assert.True(
            CreateValidator().Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("polling", 0)]
    [InlineData("polling", 301)]
    [InlineData("attempts", 0)]
    [InlineData("attempts", 11)]
    [InlineData("initial-delay", 4)]
    [InlineData("initial-delay", 3601)]
    [InlineData("maximum-delay", 4)]
    [InlineData("maximum-delay", 86401)]
    [InlineData("lease", 59)]
    [InlineData("lease", 1801)]
    [InlineData("batch", 0)]
    [InlineData("batch", 101)]
    [InlineData("retention", 0)]
    [InlineData("retention", 366)]
    public void InvalidOptions_AreRejected(
        string field, int value)
    {
        var options = new WorkspaceInvitationDeliveryOptions();

        switch (field)
        {
            case "polling":
                options.PollingIntervalSeconds = value;
                break;

            case "attempts":
                options.MaxAttempts = value;
                break;

            case "initial-delay":
                options.InitialRetryDelaySeconds = value;
                break;

            case "maximum-delay":
                options.MaxRetryDelaySeconds = value;
                break;

            case "lease":
                options.LeaseDurationSeconds = value;
                break;

            case "batch":
                options.BatchSize = value;
                break;

            case "retention":
                options.TerminalRetentionDays = value;
                break;
        }

        Assert.True(
            CreateValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void MaximumDelay_BelowInitialDelay_IsRejected()
    {
        var options = new WorkspaceInvitationDeliveryOptions
        {
            InitialRetryDelaySeconds = 60,
            MaxRetryDelaySeconds = 30
        };

        Assert.True(
            CreateValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void EnabledDelivery_RequiresEnabledEmail()
    {
        var options = new WorkspaceInvitationDeliveryOptions
        {
            Enabled = true
        };

        Assert.True(
            CreateValidator().Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(89, false)]
    [InlineData(90, true)]
    [InlineData(180, true)]
    public void EnabledDelivery_RequiresSufficientLease(
        int leaseSeconds, bool expected)
    {
        var options = new WorkspaceInvitationDeliveryOptions
        {
            Enabled = true,
            LeaseDurationSeconds = leaseSeconds
        };

        Assert.Equal(
            expected,
            CreateValidator(true)
                .Validate(null, options).Succeeded);
    }
}
