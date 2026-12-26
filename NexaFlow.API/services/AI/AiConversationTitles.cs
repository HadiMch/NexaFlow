using System.Text.RegularExpressions;

namespace NexaFlow.API.Services.AI;

public static partial class AiConversationTitles
{
    public const int MaximumLength = 160;

    public const string DefaultTitle = "New conversation";

    public static string? Normalize(string? title)
    {
        if (string.IsNullOrWhiteSpace(title) ||
            title.Any(char.IsControl))
        {
            return null;
        }

        var normalized = WhitespacePattern()
            .Replace(title.Trim(), " ");

        return normalized.Length <= MaximumLength
            ? normalized
            : null;
    }

    public static string FromPrompt(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return DefaultTitle;
        }

        var sanitized = new string(
            prompt.Select(character =>
                char.IsControl(character) ? ' ' : character)
                .ToArray());

        var normalized = WhitespacePattern()
            .Replace(sanitized.Trim(), " ");

        if (normalized.Length == 0)
        {
            return DefaultTitle;
        }

        if (normalized.Length <= 80)
        {
            return normalized;
        }

        var length = 77;

        if (char.IsHighSurrogate(normalized[length - 1]))
        {
            length--;
        }

        return normalized[..length].TrimEnd() + "...";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
