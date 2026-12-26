using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferMultiAccountTestHelper
{
    public static async Task<(string SessionId, string Csrf)>
        LoginIndependentAsync(
            AuthenticationTestFixture fixture,
            string email)
    {
        fixture.ClearSessionSelection();

        var csrf = await LoginAsync(fixture, email);

        var sessionId = fixture.SelectedSessionId;

        Assert.False(string.IsNullOrWhiteSpace(sessionId));

        return (sessionId!, csrf);
    }
}
