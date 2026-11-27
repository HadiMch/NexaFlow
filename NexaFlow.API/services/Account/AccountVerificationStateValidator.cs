using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Account;

public sealed class AccountVerificationStateValidator(
    AppDbContext db)
{
    public async Task<bool> IsCurrentAsync(
        string userId,
        string originalEmail,
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(originalEmail) ||
            string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return false;
        }

        var account = await db.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new
            {
                item.IsActive,
                item.EmailConfirmed,
                item.Email,
                item.SecurityStamp
            })
            .SingleOrDefaultAsync(cancellationToken);

        return account is not null &&
            account.IsActive &&
            account.EmailConfirmed &&
            string.Equals(
                account.Email,
                originalEmail,
                StringComparison.Ordinal) &&
            string.Equals(
                account.SecurityStamp,
                expectedSecurityStamp,
                StringComparison.Ordinal);
    }
}
