using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieBounds
{
    public const int MaximumChunks = 4;
    public const int MaximumChunkLength = 3800;
    public const int MaximumTicketLength = MaximumChunks * MaximumChunkLength;

    private const string ChunkPrefix = "chunks-";

    public static bool IsValid(
        IRequestCookieCollection cookies,
        string name)
    {
        var value = cookies[name];

        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (!value.StartsWith(
                ChunkPrefix,
                StringComparison.Ordinal))
        {
            return value.Length <= MaximumChunkLength;
        }

        if (!int.TryParse(
                value.AsSpan(ChunkPrefix.Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var count) ||
            count < 1 ||
            count > MaximumChunks ||
            value != ChunkPrefix +
                count.ToString(CultureInfo.InvariantCulture))
        {
            return false;
        }

        var totalLength = 0;

        for (var index = 1; index <= count; index++)
        {
            var chunk = cookies[
                name + "C" +
                index.ToString(CultureInfo.InvariantCulture)];

            if (string.IsNullOrEmpty(chunk) ||
                chunk.Length > MaximumChunkLength)
            {
                return false;
            }

            totalLength += chunk.Length;

            if (totalLength > MaximumTicketLength)
            {
                return false;
            }
        }

        return true;
    }
}
