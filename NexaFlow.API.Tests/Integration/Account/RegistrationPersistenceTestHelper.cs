using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class RegistrationPersistenceTestHelper
{
    internal static PendingAccountRegistration CreateRequest(
        ApplicationUser user)
    {
        var timestamp = DateTime.UtcNow;

        var now = new DateTime(
            timestamp.Ticks - timestamp.Ticks % 10,
            DateTimeKind.Utc);

        return new PendingAccountRegistration
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Email = user.Email!,
            NormalizedEmail = user.NormalizedEmail!,
            WorkspaceName = "Initial Workspace",
            TokenHash = new string('A', 64),
            SecurityStamp = user.SecurityStamp!,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
