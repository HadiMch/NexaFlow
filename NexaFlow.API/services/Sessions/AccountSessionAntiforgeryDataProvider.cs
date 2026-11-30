using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionAntiforgeryDataProvider
    : IAntiforgeryAdditionalDataProvider
{
    private const string AnonymousData = "anonymous:v1";
    private const string SessionPrefix = "session:v1:";

    public string GetAdditionalData(HttpContext context)
    {
        return GetExpectedData(context) ??
            throw new InvalidOperationException(
                "An authenticated request requires a validated session.");
    }

    public bool ValidateAdditionalData(
        HttpContext context,
        string additionalData)
    {
        var expected = GetExpectedData(context);

        return expected is not null &&
            string.Equals(
                expected,
                additionalData,
                StringComparison.Ordinal);
    }

    private static string? GetExpectedData(
        HttpContext context)
    {
        var authenticated = context.User.Identities
            .Any(identity => identity.IsAuthenticated);

        var hasSession =
            AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out var sessionId);

        if (!authenticated)
        {
            return hasSession ? null : AnonymousData;
        }

        return hasSession
            ? SessionPrefix + sessionId.ToString("N")
            : null;
    }
}
