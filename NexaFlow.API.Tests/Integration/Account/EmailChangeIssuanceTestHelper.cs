using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class EmailChangeIssuanceTestHelper
{
    internal static PendingEmailChange CreateRequest(
        ApplicationUser user)
    {
        var email =
            $"verification-{Guid.NewGuid():N}@example.com";

        var now = DateTime.UtcNow;

        return new PendingEmailChange
        {
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = email,
            NormalizedNewEmail = email.ToUpperInvariant(),
            TokenHash = new string('A', 64),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
