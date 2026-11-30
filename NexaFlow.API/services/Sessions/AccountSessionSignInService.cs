using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionSignInService(
    AppDbContext db,
    SignInManager<ApplicationUser> signInManager,
    AccountSessionCreationService sessionCreation,
    AccountSessionRevocationService sessionRevocation,
    AccountSecurityEventWriter eventWriter)
{
    public async Task<bool> SignInAsync(
        ApplicationUser user,
        string? userAgent,
        CancellationToken ct)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var accounts = await db.Users
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "AspNetUsers"
                WHERE "Id" = {user.Id}
                FOR UPDATE
                """)
            .AsNoTracking()
            .ToListAsync(ct);

        var account = accounts.SingleOrDefault();

        if (account is null ||
            !account.IsActive ||
            !account.EmailConfirmed ||
            account.TwoFactorEnabled ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            !string.Equals(
                account.SecurityStamp,
                user.SecurityStamp,
                StringComparison.Ordinal) ||
            !string.Equals(
                account.PasswordHash,
                user.PasswordHash,
                StringComparison.Ordinal))
        {
            return false;
        }

        var session = await sessionCreation.CreateAsync(
            user.Id,
            userAgent,
            ct);

        eventWriter.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded,
            session.Id,
            session.UserAgent);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = false,
            IssuedUtc = new DateTimeOffset(session.CreatedAt),
            ExpiresUtc = new DateTimeOffset(session.ExpiresAt)
        };

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] =
            session.Id.ToString("D");

        try
        {
            AccountSessionCookieIssuance.SetSessionId(
                signInManager.Context,
                session.Id);

            AccountSessionCookieIssuance.SetExpiration(
                signInManager.Context,
                new DateTimeOffset(session.ExpiresAt));

            await signInManager.SignInAsync(user, properties);

            return true;
        }
        catch
        {
            await sessionRevocation.RevokeAsync(
                user.Id,
                session.Id,
                AccountSessionRevocationReasons.SecurityChange,
                CancellationToken.None);

            throw;
        }
    }
}
