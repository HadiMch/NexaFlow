using System.Runtime.CompilerServices;
using System.Text;

namespace NexaFlow.API.Services.AI;

internal static class AiServerSentEventReader
{
    internal static async IAsyncEnumerable<string> ReadAsync(
        Stream stream,
        [EnumeratorCancellation]
        CancellationToken ct = default)
    {
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: true);

        var buffer = new char[4096];
        var line = new StringBuilder();
        var data = new StringBuilder();

        var hasData = false;
        var previousWasCarriageReturn = false;

        while (true)
        {
            var count = await reader.ReadAsync(
                buffer.AsMemory(),
                ct);

            if (count == 0)
            {
                break;
            }

            for (var index = 0; index < count; index++)
            {
                ct.ThrowIfCancellationRequested();

                var character = buffer[index];

                if (character == '\n' &&
                    previousWasCarriageReturn)
                {
                    previousWasCarriageReturn = false;
                    continue;
                }

                previousWasCarriageReturn = character == '\r';

                if (character is not ('\r' or '\n'))
                {
                    if (line.Length >=
                        AiProviderStreamLimits.MaximumEventCharacters)
                    {
                        throw new AiProviderStreamException(
                            "The AI provider exceeded the stream line limit.");
                    }

                    line.Append(character);
                    continue;
                }

                if (line.Length == 0)
                {
                    if (hasData)
                    {
                        var payload = data.ToString();

                        data.Clear();
                        hasData = false;

                        yield return payload;
                    }

                    continue;
                }

                var field = line.ToString();
                line.Clear();

                if (field != "data" &&
                    !field.StartsWith("data:",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                var value = field == "data"
                    ? string.Empty
                    : field[5..];

                if (value.StartsWith(' '))
                {
                    value = value[1..];
                }

                var separatorLength = hasData ? 1 : 0;

                if (data.Length +
                    separatorLength +
                    value.Length >
                    AiProviderStreamLimits.MaximumEventCharacters)
                {
                    throw new AiProviderStreamException(
                        "The AI provider exceeded the stream event limit.");
                }

                if (hasData)
                {
                    data.Append('\n');
                }

                data.Append(value);
                hasData = true;
            }
        }

        // An unfinished event at EOF is not a completed SSE event.
        // The higher-level reader requires an explicit completion marker.
    }
}
