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
        CancellationToken ct,
        bool rememberMe = false)
    {
        var sessionId = await SignInWithSessionAsync(
            user, userAgent, ct, rememberMe);

        return sessionId.HasValue;
    }

    public async Task<Guid?> SignInWithSessionAsync(
        ApplicationUser user,
        string? userAgent,
        CancellationToken ct,
        bool rememberMe = false)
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
            return null;
        }

        var session = await sessionCreation.CreateAsync(
            user.Id,
            userAgent,
            ct,
            isPersistent: rememberMe);

        eventWriter.Add(
            user.Id,
            AccountSecurityEventType.SignInSucceeded,
            session.Id,
            session.UserAgent);

        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(CancellationToken.None);

        await AccountSessionSignInCookieIssuer.IssueAsync(
            user,
            session,
            signInManager,
            sessionRevocation);

        return session.Id;
    }
}