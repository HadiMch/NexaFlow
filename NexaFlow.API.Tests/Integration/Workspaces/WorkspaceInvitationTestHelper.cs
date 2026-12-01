using System.Security.Cryptography;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceInvitationTestHelper
{
    public static WorkspaceInvitation CreateInvitation(
        Guid workspaceId,
        string ownerId,
        string recipientEmail = "recipient@example.com")
    {
        var now = DateTime.UtcNow;

        return new WorkspaceInvitation
        {
            WorkspaceId = workspaceId,
            InvitedByUserId = ownerId,
            RecipientEmail = recipientEmail,
            NormalizedRecipientEmail =
                recipientEmail.ToUpperInvariant(),
            TokenHash = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)),
            CreatedAt = now,
            ExpiresAt = now.AddHours(24)
        };
    }
}
