using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationLinkTests
{
    private readonly WorkspaceInvitationTokenService tokens =
        new(new AccountVerificationTokenService());

    private WorkspaceInvitationLinkBuilder CreateBuilder()
    {
        return new WorkspaceInvitationLinkBuilder(
            Microsoft.Extensions.Options.Options.Create(new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173"
            }),
            tokens);
    }

    [Fact]
    public void ValidInvitation_UsesConfiguredOriginAndPath()
    {
        var link = CreateBuilder().BuildLink(
            Guid.NewGuid(), tokens.GenerateToken());

        var uri = new Uri(link);

        Assert.Equal("https", uri.Scheme);
        Assert.Equal("localhost", uri.Host);
        Assert.Equal(5173, uri.Port);
        Assert.Equal("/workspaces/invitation", uri.AbsolutePath);
    }

    [Fact]
    public void TokenAndIdentifier_AreStoredOnlyInFragment()
    {
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();

        var uri = new Uri(CreateBuilder().BuildLink(id, token));

        Assert.Empty(uri.Query);
        Assert.DoesNotContain(token, uri.AbsolutePath);

        var fragment = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        Assert.Equal(id.ToString("D"),
            fragment["invitationId"].ToString());

        Assert.Equal(token,
            fragment["token"].ToString());

        Assert.Equal(2, fragment.Count);
    }

    [Fact]
    public void EmptyIdentifier_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateBuilder().BuildLink(
                Guid.Empty, tokens.GenerateToken()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("https://malicious.example")]
    [InlineData("token&redirect=external")]
    public void InvalidToken_IsRejected(string token)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateBuilder().BuildLink(Guid.NewGuid(), token));
    }
}
