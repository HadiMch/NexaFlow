using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiBusinessContextReplayValidatorTests
{
    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, true, true, true)]
    [InlineData(false, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(null, null, false, false)]
    [InlineData(null, null, true, false)]
    [InlineData(null, false, false, false)]
    [InlineData(true, null, true, false)]
    [InlineData(null, null, null, false)]
    [InlineData(true, true, null, false)]
    public void ReplayRequiresMatchingKnownContext(
        bool? userContext,
        bool? assistantContext,
        bool? requestedContext,
        bool expected)
    {
        Assert.Equal(
            expected,
            AiBusinessContextReplayValidator.Matches(
                userContext,
                assistantContext,
                requestedContext));
    }
}
