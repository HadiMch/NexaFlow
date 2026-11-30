using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieWriter
{
    public static void Append(
        HttpContext context,
        string name,
        string? value,
        CookieOptions options)
    {
        if (string.IsNullOrEmpty(value) ||
            value.Length > AccountSessionCookieBounds.MaximumTicketLength ||
            value.StartsWith("chunks-", StringComparison.Ordinal) ||
            !value.All(IsTicketCharacter))
        {
            throw new ArgumentException(
                "Invalid authentication ticket.",
                nameof(value));
        }

        var chunkLength =
            AccountSessionCookieBounds.MaximumChunkLength;

        if (value.Length <= chunkLength)
        {
            context.Response.Cookies.Append(
                name,
                value,
                options);

            return;
        }

        var count =
            (value.Length + chunkLength - 1) / chunkLength;

        context.Response.Cookies.Append(
            name,
            "chunks-" + count.ToString(CultureInfo.InvariantCulture),
            options);

        for (var index = 0; index < count; index++)
        {
            var offset = index * chunkLength;

            var length = Math.Min(
                chunkLength,
                value.Length - offset);

            context.Response.Cookies.Append(
                GetChunkName(name, index + 1),
                value.Substring(offset, length),
                options);
        }
    }

    public static void Delete(
        HttpContext context,
        string name,
        CookieOptions options)
    {
        context.Response.Cookies.Delete(name, options);

        // Never trust the chunk count supplied by the client.
        for (var index = 1;
            index <= AccountSessionCookieBounds.MaximumChunks;
            index++)
        {
            var chunkName = GetChunkName(name, index);

            if (context.Request.Cookies.ContainsKey(chunkName))
            {
                context.Response.Cookies.Delete(
                    chunkName,
                    options);
            }
        }
    }

    private static string GetChunkName(
        string name,
        int index) =>
        name + "C" +
        index.ToString(CultureInfo.InvariantCulture);

    private static bool IsTicketCharacter(char value) =>
        char.IsAsciiLetterOrDigit(value) ||
        value is '-' or '_';
}
