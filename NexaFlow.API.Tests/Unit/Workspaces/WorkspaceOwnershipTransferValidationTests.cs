using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceOwnershipTransferValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("user\nid")]
    [InlineData("user\0id")]
    public void InvalidUserId_IsRejected(string? userId)
    {
        Assert.False(
            WorkspaceOwnershipTransferValidation
                .IsValidUserId(userId));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(450)]
    public void ValidUserId_IsAccepted(int length)
    {
        Assert.True(
            WorkspaceOwnershipTransferValidation
                .IsValidUserId(new string('a', length)));
    }

    [Fact]
    public void OverlongUserId_IsRejected()
    {
        Assert.False(
            WorkspaceOwnershipTransferValidation
                .IsValidUserId(new string('a', 451)));
    }

    [Theory]
    [InlineData(null, "recipient")]
    [InlineData("owner", null)]
    [InlineData("", "recipient")]
    [InlineData("owner", "")]
    [InlineData("same", "same")]
    public void InvalidParticipants_AreRejected(
        string? owner,
        string? recipient)
    {
        Assert.False(
            WorkspaceOwnershipTransferValidation
                .IsValidRequest(
                    Guid.NewGuid(), owner, recipient));
    }

    [Fact]
    public void EmptyWorkspaceId_IsRejected()
    {
        Assert.False(
            WorkspaceOwnershipTransferValidation
                .IsValidRequest(
                    Guid.Empty, "owner", "recipient"));
    }

    [Fact]
    public void ValidRequest_IsAccepted()
    {
        Assert.True(
            WorkspaceOwnershipTransferValidation
                .IsValidRequest(
                    Guid.NewGuid(), "owner", "recipient"));
    }
}
