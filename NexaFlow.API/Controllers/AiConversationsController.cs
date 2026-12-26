using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Controllers;

[Authorize]
[ApiController]
[Route("api/ai-assistant/conversations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class AiConversationsController(
    IOptions<AiConversationOptions> options)
    : ControllerBase
{
    private bool IsEnabled => options.Value.Enabled;

    private ObjectResult FeatureUnavailable()
    {
        return StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            new
            {
                message = "Conversation history is temporarily unavailable."
            });
    }

    private T Resolve<T>() where T : notnull
    {
        return HttpContext.RequestServices
            .GetRequiredService<T>();
    }
}
