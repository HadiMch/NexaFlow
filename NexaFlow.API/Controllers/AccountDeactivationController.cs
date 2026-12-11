using Fido2NetLib;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/deactivation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountDeactivationController(
    IOptions<IdentityOptions> identityOptions,
    UserManager<ApplicationUser> users,
    IAntiforgery antiforgery,
    IAccountDeactivationService deactivation)
    : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.AccountDeactivationPolicy)]
    public async Task<IActionResult> Deactivate(
        [FromBody] AccountDeactivationRequest request,
        CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest(new { code = "invalid_antiforgery_token" });

        if (!request.ConfirmDeactivation)
        {
            return BadRequest(new
            {
                code = "confirmation_required"
            });
        }

        var context = await AccountMfaRequestContext.ReadAsync(
            HttpContext,
            users,
            identityOptions.Value);

        if (context is null)
            return Unauthorized();

        AccountDeactivationStatus result;

        try
        {
            result = await deactivation.DeactivateAsync(
                context.UserId,
                context.SessionId,
                context.SecurityStamp,
                request.Password,
                request.Code,
                request.UseRecoveryCode,
                ct,
                request.PasskeyCeremonyId,
                request.PasskeyAssertion);
        }
        catch (Fido2VerificationException)
        {
            return Unauthorized(new
            {
                code = "reauthentication_failed",
                message = "The supplied verification was not accepted."
            });
        }
        return result switch
        {
            AccountDeactivationStatus.Success =>
                Ok(new { code = "account_deactivated" }),

            AccountDeactivationStatus.InvalidAccount or
            AccountDeactivationStatus.InvalidSession =>
                Unauthorized(),

            AccountDeactivationStatus.InvalidPassword or
            AccountDeactivationStatus.InvalidSecondFactor =>
                Unauthorized(new
                {
                    code = "reauthentication_failed",
                    message = "The supplied verification was not accepted."
                }),

            AccountDeactivationStatus.OwnsWorkspaces =>
                Conflict(new
                {
                    code = "workspace_ownership_required",
                    message = "Transfer workspace ownership before deactivating this account."
                }),

            AccountDeactivationStatus.VerificationUnavailable =>
                Conflict(new
                {
                    code = "verification_unavailable"
                }),

            AccountDeactivationStatus.LockedOut =>
                StatusCode(StatusCodes.Status423Locked),

            AccountDeactivationStatus.ConcurrentModification =>
                Conflict(new
                {
                    code = "concurrent_modification"
                }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
