using NexaFlow.API.Tests.Integration.Infrastructure;
using System.Net;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.AI;

internal sealed class AiConversationSessionFixture
    : IAsyncDisposable
{
    public AuthenticationTestFixture Authentication { get; }

    public ApplicationUser User { get; }

    public Workspace Workspace { get; }

    public HttpClient Client => Authentication.Client;

    private AiConversationSessionFixture(
        AuthenticationTestFixture authentication,
        ApplicationUser user,
        Workspace workspace)
    {
        Authentication = authentication;
        User = user;
        Workspace = workspace;
    }

    public static async Task<AiConversationSessionFixture>
        CreateAsync(AiTestStreamingProvider? streamingProvider = null)
    {
        var authentication = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true,
            enableAiConversations: true,
            aiStreamingProvider: streamingProvider);

        try
        {
            await authentication.AssertDatabaseReadyAsync();

            var user = await authentication.CreateUserAsync(
                "ai-http");

            var workspace =
                await authentication.CreateWorkspaceAsync(user);

            var csrf = await authentication.GetCsrfAsync();

            using var login = await authentication.LoginAsync(
                csrf, user.Email!);

            Assert.True(
                login.StatusCode == HttpStatusCode.OK,
                $"Login returned {(int)login.StatusCode}: " +
                await login.Content.ReadAsStringAsync());

            authentication.SelectWorkspace(workspace.Id);

            return new AiConversationSessionFixture(
                authentication, user, workspace);
        }
        catch
        {
            await authentication.DisposeAsync();
            throw;
        }
    }

    public Task<string> GetCsrfAsync()
    {
        return Authentication.GetCsrfAsync();
    }

    public ValueTask DisposeAsync()
    {
        return Authentication.DisposeAsync();
    }
}
