using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiBusinessContextAvailabilityService(
    IOptions<AiConversationOptions> options)
{
    public bool IsAvailable =>
        options.Value.Enabled &&
        options.Value.BusinessContextEnabled;

    public bool IsRequestAllowed(bool requested)
    {
        return !requested || IsAvailable;
    }
}
