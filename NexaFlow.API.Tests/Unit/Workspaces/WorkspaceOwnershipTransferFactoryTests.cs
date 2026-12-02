using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceOwnershipTransferFactoryTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_PopulatesExpectedValues()
    {
        var factory = new WorkspaceOwnershipTransferFactory(
            new FixedTimeProvider());

        var workspaceId = Guid.NewGuid();

        var transfer = factory.Create(
            workspaceId, "owner", "recipient");

        Assert.NotEqual(Guid.Empty, transfer.Id);
        Assert.Equal(workspaceId, transfer.WorkspaceId);
        Assert.Equal("owner", transfer.RequestedByUserId);
        Assert.Equal("recipient", transfer.RecipientUserId);
        Assert.Equal(Now.UtcDateTime, transfer.CreatedAt);
        Assert.Equal(
            Now.AddHours(24).UtcDateTime,
            transfer.ExpiresAt);

        Assert.Null(transfer.AcceptedAt);
        Assert.Null(transfer.DeclinedAt);
        Assert.Null(transfer.CancelledAt);
        Assert.NotEqual(Guid.Empty, transfer.ConcurrencyStamp);
    }

    [Fact]
    public void Create_GeneratesIndependentIdentifiers()
    {
        var factory = new WorkspaceOwnershipTransferFactory(
            new FixedTimeProvider());

        var workspaceId = Guid.NewGuid();

        var first = factory.Create(
            workspaceId, "owner", "recipient");

        var second = factory.Create(
            workspaceId, "owner", "recipient");

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(
            first.ConcurrencyStamp,
            second.ConcurrencyStamp);
    }

    [Theory]
    [InlineData("", "recipient")]
    [InlineData("owner", "")]
    [InlineData("same", "same")]
    public void Create_InvalidParticipants_Throws(
        string owner,
        string recipient)
    {
        var factory = new WorkspaceOwnershipTransferFactory(
            new FixedTimeProvider());

        Assert.Throws<ArgumentException>(() =>
            factory.Create(
                Guid.NewGuid(), owner, recipient));
    }

    [Fact]
    public void Create_EmptyWorkspace_Throws()
    {
        var factory = new WorkspaceOwnershipTransferFactory(
            new FixedTimeProvider());

        Assert.Throws<ArgumentException>(() =>
            factory.Create(
                Guid.Empty, "owner", "recipient"));
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
