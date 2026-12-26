using Microsoft.AspNetCore.Mvc;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    [HttpGet("capabilities")]
    public IActionResult Capabilities()
    {
        return Ok(new
        {
            persistentConversations = IsEnabled,
            streaming = IsEnabled &&
                Resolve<Microsoft.Extensions.Options.IOptions<
                    NexaFlow.API.Options.AiConversationOptions>>()
                    .Value.StreamingEnabled,
            businessContext = IsEnabled &&
                Resolve<Microsoft.Extensions.Options.IOptions<
                    NexaFlow.API.Options.AiConversationOptions>>()
                    .Value.BusinessContextEnabled
        });
    }
}
