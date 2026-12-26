using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationLoginService(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessionEligibility,
    AccountSecurityEventWriter securityEvents,
    ILogger<ExternalAuthenticationLoginService> logger)
{
    public async Task<ApplicationUser?> FindLinkedUserAsync(
        string provider,
        ClaimsPrincipal principal)
    {
        if (!TryGetIdentityKey(provider, principal, out var key))
            return null;

        return await users.FindByLoginAsync(provider, key);
    }

    public async Task<IdentityResult> LinkAsync(
        ApplicationUser user,
        string provider,
        ClaimsPrincipal principal,
        Guid sessionId,
        string expectedSecurityStamp,
        CancellationToken ct = default)
    {
        logger.LogInformation(
            "[ExternalAuth][17] Link service entered. Provider={Provider}",
            provider);

        var providerSupported =
            ExternalAuthenticationProviders.IsSupported(provider);

        var issuerClaim = principal.FindFirst("iss");
        var subjectClaim = principal.FindFirst("sub");

        var claimTypes = string.Join(
            ",",
            principal.Claims
                .Select(claim => claim.Type)
                .Distinct());

        logger.LogInformation(
            "[ExternalAuth][17A] External principal inspected. Authenticated={Authenticated}; AuthenticationType={AuthenticationType}; HasIssuer={HasIssuer}; HasSubject={HasSubject}; ClaimTypes={ClaimTypes}",
            principal.Identity?.IsAuthenticated,
            principal.Identity?.AuthenticationType,
            issuerClaim is not null,
            subjectClaim is not null,
            claimTypes);

        var key = string.Empty;

        var identityKeyValid = providerSupported &&
            TryGetIdentityKey(provider, principal, out key);

        if (!providerSupported || !identityKeyValid)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-17] Provider or external identity validation failed. ProviderSupported={ProviderSupported}; IdentityKeyValid={IdentityKeyValid}",
                providerSupported,
                identityKeyValid);

            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidExternalIdentity",
                Description = "The external identity is invalid."
            });
        }

        logger.LogInformation(
            "[ExternalAuth][18] Provider and external identity validated.");

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        logger.LogInformation(
            "[ExternalAuth][19] Database transaction started.");

        var lockedUser = await accountLock.AcquireAsync(user.Id, ct);

        if (lockedUser is null)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-19] Account lock acquisition failed.");

            return IdentityResult.Failed(new IdentityError
            {
                Code = "AccountUnavailable",
                Description = "The account is unavailable."
            });
        }

        logger.LogInformation(
            "[ExternalAuth][20] Account lock acquired.");

        var sessionEligible = await sessionEligibility.IsEligibleAsync(
            lockedUser,
            sessionId,
            expectedSecurityStamp,
            ct);

        logger.LogInformation(
            "[ExternalAuth][21] Session eligibility evaluated. Eligible={Eligible}",
            sessionEligible);

        if (!sessionEligible)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-21] Session eligibility failed.");

            return IdentityResult.Failed(new IdentityError
            {
                Code = "InvalidExternalAuthenticationContext",
                Description = "The account session is no longer valid."
            });
        }

        var existing = await users.FindByLoginAsync(provider, key);

        logger.LogInformation(
            "[ExternalAuth][22] Existing external login lookup completed. Found={Found}",
            existing is not null);

        if (existing is not null)
        {
            if (existing.Id == lockedUser.Id)
            {
                logger.LogInformation(
                    "[ExternalAuth][22A] External login already belongs to this account.");

                return IdentityResult.Success;
            }

            logger.LogWarning(
                "[ExternalAuth][REJECT-22] External login belongs to another account.");

            return IdentityResult.Failed(new IdentityError
            {
                Code = "ExternalLoginAlreadyLinked",
                Description = "This external identity is already linked."
            });
        }

        IdentityResult result;

        try
        {
            logger.LogInformation(
                "[ExternalAuth][23] Calling Identity AddLoginAsync.");

            result = await users.AddLoginAsync(
                lockedUser,
                new UserLoginInfo(provider, key, provider));

            logger.LogInformation(
                "[ExternalAuth][24] AddLoginAsync returned. Succeeded={Succeeded}; ErrorCodes={ErrorCodes}",
                result.Succeeded,
                string.Join(",", result.Errors.Select(error => error.Code)));
        }
        catch (Exception exception) when (
            IsExternalLoginUniquenessConflict(exception))
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-24] External login uniqueness conflict. ExceptionType={ExceptionType}",
                exception.GetType().Name);

            await transaction.RollbackAsync(CancellationToken.None);

            return IdentityResult.Failed(new IdentityError
            {
                Code = "ExternalLoginAlreadyLinked",
                Description = "This external identity is already linked."
            });
        }
        catch (Exception exception)
        {
            logger.LogError(
                "[ExternalAuth][ERROR-24] AddLoginAsync threw. ExceptionType={ExceptionType}; HResult={HResult}",
                exception.GetType().Name,
                exception.HResult);

            throw;
        }

        if (!result.Succeeded)
        {
            logger.LogWarning(
                "[ExternalAuth][REJECT-24] Identity rejected AddLoginAsync.");

            return result;
        }

        securityEvents.Add(
            lockedUser.Id,
            AccountSecurityEventType.ExternalLoginLinked,
            sessionId: sessionId);

        try
        {
            await db.SaveChangesAsync(ct);

            logger.LogInformation(
                "[ExternalAuth][25] Database SaveChanges succeeded.");

            await transaction.CommitAsync(ct);

            logger.LogInformation(
                "[ExternalAuth][26] Database transaction committed.");
        }
        catch (Exception exception)
        {
            logger.LogError(
                "[ExternalAuth][ERROR-25-26] Database persistence failed. ExceptionType={ExceptionType}; HResult={HResult}",
                exception.GetType().Name,
                exception.HResult);

            throw;
        }

        return IdentityResult.Success;
    }
    private static bool IsExternalLoginUniquenessConflict(
        Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is not Npgsql.PostgresException postgres)
                continue;

            return postgres.SqlState ==
                    Npgsql.PostgresErrorCodes.UniqueViolation &&
                postgres.TableName == "AspNetUserLogins" &&
                postgres.ConstraintName == "PK_AspNetUserLogins";
        }

        return false;
    }
    private static bool TryGetIdentityKey(
        string provider,
        ClaimsPrincipal principal,
        out string key)
    {
        return ExternalAuthenticationIdentityKey.TryCreate(
            provider,
            principal.FindFirst("iss")?.Value,
            principal.FindFirst("sub")?.Value,
            out key);
    }
}