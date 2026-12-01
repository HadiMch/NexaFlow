using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationTokenValidationTests
{
    private readonly WorkspaceInvitationTokenService service =
        new(new AccountVerificationTokenService());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("abc+/")]
    public void InvalidToken_IsRejected(string? token)
    {
        Assert.False(service.IsValidToken(token));

        Assert.False(service.MatchesToken(
            token, new string('A', 64)));
    }

    [Theory]
    [InlineData(42)]
    [InlineData(44)]
    [InlineData(4096)]
    public void InvalidLength_IsRejected(int length)
    {
        Assert.False(service.IsValidToken(
            new string('A', length)));
    }

    [Theory]
    [InlineData('+')]
    [InlineData('/')]
    [InlineData('=')]
    [InlineData(' ')]
    [InlineData('\n')]
    public void InvalidCharacter_IsRejected(char character)
    {
        var token = service.GenerateToken();

        var modified = character + token[1..];

        Assert.False(service.IsValidToken(modified));
    }

    [Fact]
    public void NonCanonicalEncoding_IsRejected()
    {
        var token = new string('A', 42) + "B";

        Assert.False(service.IsValidToken(token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    public void MalformedHash_DoesNotAuthenticate(
        string? hash)
    {
        Assert.False(service.MatchesToken(
            service.GenerateToken(), hash));
    }

    [Fact]
    public void InvalidToken_CannotBeHashed()
    {
        Assert.Throws<ArgumentException>(
            () => service.HashToken("invalid"));
    }
}
