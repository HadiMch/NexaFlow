namespace NexaFlow.API.Services.AI;

public static class AiConversationMessageValidator
{
    public const int MaximumUserMessageLength = 1000;

    public const int MaximumAssistantMessageLength = 65536;

    public static string? NormalizeUserMessage(string? message)
    {
        return Normalize(message, MaximumUserMessageLength);
    }

    public static string? NormalizeAssistantMessage(string? message)
    {
        return Normalize(message, MaximumAssistantMessageLength);
    }

    private static string? Normalize(
        string? message,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(message) ||
            message.Length > maximumLength)
        {
            return null;
        }

        for (var index = 0; index < message.Length; index++)
        {
            var character = message[index];

            if (char.IsControl(character) &&
                character is not '\n' and not '\r' and not '\t')
            {
                return null;
            }

            if (char.IsHighSurrogate(character))
            {
                if (index + 1 >= message.Length ||
                    !char.IsLowSurrogate(message[index + 1]))
                {
                    return null;
                }

                index++;
            }
            else if (char.IsLowSurrogate(character))
            {
                return null;
            }
        }

        return message.Trim();
    }
}
