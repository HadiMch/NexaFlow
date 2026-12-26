using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationDeliveryWriterEligibilityTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("revoked")]
    [InlineData("empty-id")]
    [InlineData("empty-workspace")]
    [InlineData("future-created")]
    public async Task IneligibleInvitation_CannotBeEnqueued(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("writer-ineligible");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryWriterTestHelper();

        var token = helper.AssignToken(invitation);

        switch (scenario)
        {
            case "expired":
                invitation.CreatedAt = DateTime.UtcNow.AddDays(-2);
                invitation.ExpiresAt = DateTime.UtcNow.AddDays(-1);
                break;

            case "accepted":
                invitation.AcceptedAt = invitation.CreatedAt;
                invitation.AcceptedByUserId = owner.Id;
                break;

            case "declined":
                invitation.DeclinedAt = invitation.CreatedAt;
                break;

            case "revoked":
                invitation.RevokedAt = invitation.CreatedAt;
                break;

            case "empty-id":
                invitation.Id = Guid.Empty;
                break;

            case "empty-workspace":
                invitation.WorkspaceId = Guid.Empty;
                break;

            case "future-created":
                invitation.CreatedAt = DateTime.UtcNow.AddHours(1);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        Assert.Throws<InvalidOperationException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(invitation, token));

        Assert.Empty(fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitationDelivery>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task IncorrectToken_CannotBeEnqueued(
        bool malformed)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("writer-wrong-token");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var invitation = CreateInvitation(
            workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryWriterTestHelper();

        helper.AssignToken(invitation);

        var wrongToken = malformed
            ? "invalid"
            : helper.Tokens.GenerateToken();

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        Assert.Throws<ArgumentException>(() =>
            helper.CreateWriter(fixture.Db)
                .Enqueue(invitation, wrongToken));

        Assert.Empty(fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitationDelivery>());
    }
}
