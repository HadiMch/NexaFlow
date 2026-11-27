using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountVerificationInvalidationTestHelper
{
    internal static async Task<(
        PendingEmailChange EmailChange,
        PendingPasswordReset PasswordReset)> CreateRequestsAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user)
    {
        var now = DateTime.UtcNow;

        now = new DateTime(
            now.Ticks - now.Ticks % 10,
            DateTimeKind.Utc);

        var newEmail = $"{Guid.NewGuid():N}@example.com";

        var emailChange = new PendingEmailChange
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = newEmail,
            NormalizedNewEmail =
                fixture.Users.NormalizeEmail(newEmail)!,
            TokenHash = new string('A', 64),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30),
            ConcurrencyStamp = Guid.NewGuid()
        };

        var passwordReset = new PendingPasswordReset
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OriginalEmail = user.Email!,
            TokenHash = new string('B', 64),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(15),
            ConcurrencyStamp = Guid.NewGuid()
        };

        fixture.Db.PendingEmailChanges.Add(emailChange);
        fixture.Db.PendingPasswordResets.Add(passwordReset);

        await fixture.Db.SaveChangesAsync();

        return (emailChange, passwordReset);
    }
}
