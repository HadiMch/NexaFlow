using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationOptionsTests
{
    private readonly WorkspaceInvitationOptionsValidator validator =
        new();

    [Fact]
    public void DefaultOptions_AreValid()
    {
        var options = new WorkspaceInvitationOptions();

        Assert.Equal(24, options.ExpirationHours);
        Assert.Equal(5, options.ResendCooldownMinutes);
        Assert.Equal(100, options.MaximumPendingPerWorkspace);

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    [InlineData(168)]
    public void ValidExpiration_IsAccepted(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            ExpirationHours = value
        };

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(169)]
    [InlineData(int.MaxValue)]
    public void InvalidExpiration_IsRejected(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            ExpirationHours = value
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(60)]
    public void ValidCooldown_IsAccepted(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            ResendCooldownMinutes = value
        };

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(61)]
    public void InvalidCooldown_IsRejected(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            ResendCooldownMinutes = value
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(500)]
    public void ValidPendingLimit_IsAccepted(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            MaximumPendingPerWorkspace = value
        };

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(501)]
    public void InvalidPendingLimit_IsRejected(int value)
    {
        var options = new WorkspaceInvitationOptions
        {
            MaximumPendingPerWorkspace = value
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Fact]
    public void MultipleInvalidValues_ReportAllFailures()
    {
        var options = new WorkspaceInvitationOptions
        {
            ExpirationHours = 0,
            ResendCooldownMinutes = 0,
            MaximumPendingPerWorkspace = 0
        };

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Equal(3, result.Failures!.Count());
    }
}
