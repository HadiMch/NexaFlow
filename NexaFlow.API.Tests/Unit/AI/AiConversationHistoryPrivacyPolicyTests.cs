using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationHistoryPrivacyPolicyTests
{
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(null, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(null, true, true)]
    public void HistoryRespectsContextSelection(
        bool? historicalContext,
        bool requestedContext,
        bool expected)
    {
        var message = new AiConversationMessage
        {
            BusinessContextRequested = historicalContext
        };

        Assert.Equal(
            expected,
            AiConversationHistoryPrivacyPolicy.CanInclude(
                message,
                requestedContext));
    }
}
