using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationRecipientTests
{
    private readonly WorkspaceInvitationRecipientService service =
        new(new UpperInvariantLookupNormalizer());

    [Theory]
    [InlineData("member@example.com")]
    [InlineData("Member@Example.com")]
    [InlineData("  Member@Example.com  ")]
    public void ValidEmail_IsNormalized(string input)
    {
        Assert.True(service.TryNormalize(
            input,
            out var email,
            out var normalized));

        Assert.Equal(input.Trim(), email);

        Assert.Equal(
            "MEMBER@EXAMPLE.COM",
            normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("member@")]
    [InlineData("@example.com")]
    [InlineData("Member <member@example.com>")]
    [InlineData("member@example.com\r\nBcc: other@example.com")]
    [InlineData("member@example.com\n")]
    [InlineData("member@example.com\t")]
    public void InvalidEmail_IsRejected(string? input)
    {
        Assert.False(service.TryNormalize(
            input,
            out var email,
            out var normalized));

        Assert.Empty(email);
        Assert.Empty(normalized);
    }

    [Fact]
    public void OversizedEmail_IsRejected()
    {
        var email = new string('a', 255) + "@example.com";

        Assert.False(service.TryNormalize(
            email, out _, out _));
    }
}
