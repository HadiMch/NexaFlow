using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationTokenTests
{
    private readonly WorkspaceInvitationTokenService service =
        new(new AccountVerificationTokenService());

    [Fact]
    public void GenerateToken_ReturnsValidToken()
    {
        var token = service.GenerateToken();

        Assert.Equal(43, token.Length);
        Assert.True(service.IsValidToken(token));

        Assert.Equal(32,
            WebEncoders.Base64UrlDecode(token).Length);
    }

    [Fact]
    public void GeneratedTokens_AreUnique()
    {
        var tokens = Enumerable.Range(0, 1000)
            .Select(_ => service.GenerateToken())
            .ToArray();

        Assert.Equal(tokens.Length,
            tokens.Distinct().Count());
    }

    [Fact]
    public void HashToken_ReturnsSha256Hexadecimal()
    {
        var token = service.GenerateToken();
        var hash = service.HashToken(token);

        Assert.Equal(64, hash.Length);
        Assert.Matches("^[0-9A-F]{64}$", hash);
        Assert.NotEqual(token, hash);
    }

    [Fact]
    public void HashToken_IsDeterministic()
    {
        var token = service.GenerateToken();

        Assert.Equal(
            service.HashToken(token),
            service.HashToken(token));
    }

    [Fact]
    public void OriginalToken_MatchesStoredHash()
    {
        var token = service.GenerateToken();

        Assert.True(service.MatchesToken(
            token, service.HashToken(token)));
    }

    [Fact]
    public void DifferentToken_DoesNotMatchStoredHash()
    {
        var original = service.GenerateToken();
        var different = service.GenerateToken();

        Assert.False(service.MatchesToken(
            different, service.HashToken(original)));
    }

    [Fact]
    public void ModifiedToken_DoesNotMatchStoredHash()
    {
        var token = service.GenerateToken();

        var modified =
            (token[0] == 'A' ? "B" : "A") + token[1..];

        Assert.False(service.MatchesToken(
            modified, service.HashToken(token)));
    }
}
