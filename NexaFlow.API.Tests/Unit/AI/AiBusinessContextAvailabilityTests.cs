using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiBusinessContextAvailabilityTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void AvailabilityRequiresBothFeatureFlags(
        bool conversationsEnabled,
        bool businessContextEnabled,
        bool expected)
    {
        var service =
            new AiBusinessContextAvailabilityService(
                Microsoft.Extensions.Options.Options.Create(new AiConversationOptions
                {
                    Enabled = conversationsEnabled,
                    BusinessContextEnabled =
                        businessContextEnabled
                }));

        Assert.Equal(expected, service.IsAvailable);
        Assert.Equal(expected, service.IsRequestAllowed(true));

        Assert.True(service.IsRequestAllowed(false));
    }
}
