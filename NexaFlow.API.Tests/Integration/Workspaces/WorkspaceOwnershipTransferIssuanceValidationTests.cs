using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceValidationTests
{
    [Theory]
    [InlineData(null, "recipient")]
    [InlineData("owner", null)]
    [InlineData("", "recipient")]
    [InlineData("owner", "")]
    [InlineData("same", "same")]
    [InlineData("owner\nid", "recipient")]
    public async Task InvalidParticipants_AreRejected(
        string? ownerId,
        string? recipientId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var result = await CreateService(fixture.Db)
            .IssueAsync(Guid.NewGuid(), ownerId, recipientId);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.InvalidRequest,
            result.Status);

        Assert.Null(result.TransferId);
    }

    [Fact]
    public async Task EmptyWorkspace_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var result = await CreateService(fixture.Db)
            .IssueAsync(Guid.Empty, "owner", "recipient");

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.InvalidRequest,
            result.Status);
    }

    [Fact]
    public async Task CancelledRequest_Throws()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateService(fixture.Db).IssueAsync(
                Guid.NewGuid(),
                "owner",
                "recipient",
                cancellation.Token));
    }
}
