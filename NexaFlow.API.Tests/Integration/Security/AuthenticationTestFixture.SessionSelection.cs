using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture
{
    public string? SelectedSessionId { get; private set; }

    public void SelectSession(string sessionId)
    {
        if (!AccountSessionSelector.TryParse(
                sessionId,
                out _))
        {
            throw new ArgumentException(
                "Invalid session identifier.",
                nameof(sessionId));
        }

        Client.DefaultRequestHeaders.Remove(
            AccountSessionSelector.HeaderName);

        Client.DefaultRequestHeaders.Add(
            AccountSessionSelector.HeaderName,
            sessionId);

        SelectedSessionId = sessionId;
    }

    public void ClearSessionSelection()
    {
        Client.DefaultRequestHeaders.Remove(
            AccountSessionSelector.HeaderName);

        SelectedSessionId = null;
    }
}
