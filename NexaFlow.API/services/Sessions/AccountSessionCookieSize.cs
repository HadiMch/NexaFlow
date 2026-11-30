using System.Globalization;

namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionCookieSize
{
    public static int Calculate(
        Guid sessionId,
        int ticketLength)
    {
        if (ticketLength <= 0 ||
            ticketLength >
                AccountSessionCookieBounds.MaximumTicketLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ticketLength));
        }

        var name =
            AccountSessionSelector.GetCookieName(sessionId);

        var chunkLength =
            AccountSessionCookieBounds.MaximumChunkLength;

        if (ticketLength <= chunkLength)
        {
            return name.Length + ticketLength + 3;
        }

        var count =
            (ticketLength + chunkLength - 1) / chunkLength;

        var metadata =
            "chunks-" + count.ToString(CultureInfo.InvariantCulture);

        var total = name.Length + metadata.Length + 3;

        for (var index = 1; index <= count; index++)
        {
            var chunkName =
                name + "C" +
                index.ToString(CultureInfo.InvariantCulture);

            var length = Math.Min(
                chunkLength,
                ticketLength - ((index - 1) * chunkLength));

            total += chunkName.Length + length + 3;
        }

        return total;
    }
}
