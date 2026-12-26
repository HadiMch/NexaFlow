using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupInvitationProtectionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvitationReference_ProtectsAccount(
        bool acceptedBy)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = "Synthetic invitation protection",
            CreatedAt = DateTime.UtcNow
        };

        var invitation = new WorkspaceInvitation
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspace.Id,
            InvitedByUserId = acceptedBy
                ? Guid.NewGuid().ToString()
                : user.Id,
            RecipientEmail = test.Email,
            NormalizedRecipientEmail =
                test.Users.NormalizeEmail(test.Email)!,
            TokenHash = test.Tokens.HashToken(
                test.Tokens.GenerateToken()),
            CreatedAt = DateTime.UtcNow,
            ConcurrencyStamp = Guid.NewGuid()
        };

        invitation.ExpiresAt =
            invitation.CreatedAt.AddHours(1);

        if (acceptedBy)
        {
            invitation.AcceptedByUserId = user.Id;
            invitation.AcceptedAt = invitation.CreatedAt;
        }

        test.Db.Workspaces.Add(workspace);
        test.Db.WorkspaceInvitations.Add(invitation);

        try
        {
            await test.Db.SaveChangesAsync();
            test.Db.ChangeTracker.Clear();

            var now = user.CreatedAt.AddHours(
                test.Settings.UnverifiedAccountRetentionHours + 1);

            Assert.False(
                await test.CreateCleanup(now)
                    .DeleteEligibleAccountAsync(user.Id));

            Assert.True(await test.Db.Users
                .AnyAsync(item => item.Id == user.Id));

            Assert.True(await test.Db.WorkspaceInvitations
                .AnyAsync(item => item.Id == invitation.Id));
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            await test.Db.Workspaces
                .Where(item => item.Id == workspace.Id)
                .ExecuteDeleteAsync();
        }
    }
}
