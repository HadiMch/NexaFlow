using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryPreparationTests
{
    [Theory]
    [InlineData("valid", WorkspaceInvitationDeliveryPreparationResult.Ready)]
    [InlineData("tampered", WorkspaceInvitationDeliveryPreparationResult.InvalidProtectedToken)]
    [InlineData("wrong-hash", WorkspaceInvitationDeliveryPreparationResult.InvalidProtectedToken)]
    [InlineData("wrong-purpose", WorkspaceInvitationDeliveryPreparationResult.InvalidProtectedToken)]
    [InlineData("wrong-lease", WorkspaceInvitationDeliveryPreparationResult.LeaseUnavailable)]
    [InlineData("revoked", WorkspaceInvitationDeliveryPreparationResult.InvitationIneligible)]
    [InlineData("inactive-owner", WorkspaceInvitationDeliveryPreparationResult.InvitationIneligible)]
    [InlineData("wrong-invitation", WorkspaceInvitationDeliveryPreparationResult.InvitationIneligible)]
    [InlineData("wrong-attempt", WorkspaceInvitationDeliveryPreparationResult.InvitationIneligible)]
    public async Task Preparation_ValidatesDeliverySecurity(
        string scenario,
        WorkspaceInvitationDeliveryPreparationResult expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invitation-preparation");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryPreparationTestHelper();

        var delivery = helper.Queue.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var token = helper.AssignToken(fixture, delivery);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        switch (scenario)
        {
            case "tampered":
                delivery.ProtectedToken = "invalid-protected-token";
                break;

            case "wrong-hash":
                invitation.TokenHash = helper.Security.Tokens.HashToken(
                    helper.Security.Tokens.GenerateToken());
                break;

            case "wrong-purpose":
                delivery.ProtectedToken =
                    helper.Security.Protector.Protect(
                        Guid.NewGuid(), token);
                break;
        }

        await fixture.Db.SaveChangesAsync();

        var claim = await helper.Queue.CreateClaims(fixture.Db)
            .ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(delivery.Id, claim.DeliveryId);

        switch (scenario)
        {
            case "wrong-lease":
                claim = claim with { LeaseId = Guid.NewGuid() };
                break;

            case "wrong-invitation":
                claim = claim with { InvitationId = Guid.NewGuid() };
                break;

            case "wrong-attempt":
                claim = claim with
                {
                    AttemptCount = claim.AttemptCount + 1
                };
                break;

            case "revoked":
                invitation.RevokedAt = helper.Queue.Now;
                await fixture.Db.SaveChangesAsync();
                break;

            case "inactive-owner":
                await fixture.Db.Users
                    .Where(user => user.Id == owner.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.IsActive, false));
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        using var scope = fixture.CreateIndependentScope();

        var messages = scope.ServiceProvider
            .GetRequiredService<WorkspaceInvitationMessageFactory>();

        var result = await helper.CreateService(fixture, messages)
            .PrepareAsync(claim);

        Assert.Equal(expected, result.Result);

        if (expected ==
            WorkspaceInvitationDeliveryPreparationResult.Ready)
        {
            Assert.NotNull(result.Message);
            Assert.Equal(
                invitation.RecipientEmail,
                result.Message.ToAddress);

            Assert.Equal(
                "NexaFlow - Workspace invitation",
                result.Message.Subject);

            Assert.Contains(token, result.Message.TextBody);
            Assert.Contains(token, result.Message.HtmlBody!);
            Assert.Equal(invitation.ExpiresAt, result.ExpiresAt);
        }
        else
        {
            Assert.Null(result.Message);
            Assert.Null(result.ExpiresAt);
        }
    }
}
