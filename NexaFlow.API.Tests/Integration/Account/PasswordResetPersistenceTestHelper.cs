using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class PasswordResetPersistenceTestHelper
{
    internal static PendingPasswordReset CreateRequest(
        ApplicationUser user,
        DateTime? createdAt = null)
    {
        var timestamp = createdAt ?? DateTime.UtcNow;

        // PostgreSQL timestamps use microsecond precision.
        var now = new DateTime(
            timestamp.Ticks - timestamp.Ticks % 10,
            timestamp.Kind);

        return new PendingPasswordReset
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OriginalEmail = user.Email!,
            TokenHash = new string('A', 64),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(15),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
