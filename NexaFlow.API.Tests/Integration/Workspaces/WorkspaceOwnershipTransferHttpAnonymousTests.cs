using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpAnonymousTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("accept")]
    [InlineData("decline")]
    [InlineData("cancel")]
    [InlineData("read")]
    public async Task AnonymousRequest_IsUnauthorized(string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var workspaceId = Guid.NewGuid();
        var transferId = Guid.NewGuid();

        var workspaceRoute =
            $"/api/workspaces/{workspaceId}/ownership-transfers";

        var transferRoute =
            $"/api/workspace-ownership-transfers/{transferId}";

        var route = operation switch
        {
            "create" => workspaceRoute,
            "accept" => $"{transferRoute}/accept",
            "decline" => $"{transferRoute}/decline",
            "cancel" => $"{workspaceRoute}/{transferId}/cancel",
            _ => $"{workspaceRoute}/pending"
        };

        using var request = new HttpRequestMessage(
            operation == "read" ? HttpMethod.Get : HttpMethod.Post,
            route);

        if (operation == "create")
        {
            request.Content = JsonContent.Create(new
            {
                recipientUserId = Guid.NewGuid().ToString(),
                password = AuthenticationTestFixture.Password
            });
        }

        if (operation == "accept")
        {
            request.Content = JsonContent.Create(new
            {
                password = AuthenticationTestFixture.Password
            });
        }

        using var response =
            await fixture.Client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
