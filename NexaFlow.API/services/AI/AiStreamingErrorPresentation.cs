namespace NexaFlow.API.Services.AI;

internal static class AiStreamingErrorPresentation
{
    internal static string GetMessage(string code)
    {
        return code switch
        {
            "output_limit" =>
                "The response reached its length limit. Try asking a more focused question.",

            "access_revoked" =>
                "Access to this conversation is no longer available.",

            "timeout" =>
                "The response took too long. Please try again.",

            "rate_limited" =>
                "The AI service is temporarily busy. Please try again shortly.",

            _ =>
                "The response could not be completed. Please try again."
        };
    }
}
