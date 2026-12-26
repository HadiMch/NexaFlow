using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiBusinessContextPolicyTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void BusinessContextRequiresBothPermissions(
        bool serverEnabled,
        bool explicitlyRequested,
        bool expected)
    {
        Assert.Equal(
            expected,
            AiBusinessContextPolicy.ShouldInclude(
                serverEnabled,
                explicitlyRequested));
    }
}
