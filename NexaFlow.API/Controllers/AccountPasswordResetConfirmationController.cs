using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/account/password-reset")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountPasswordResetConfirmationController(
    IAntiforgery antiforgery,
    PasswordResetConfirmationService confirmationService)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("confirm")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.PasswordResetConfirmationPolicy)]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> ConfirmPasswordReset(
        [FromBody] ConfirmPasswordResetDto request,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest(new
            {
                message = "Invalid or missing CSRF token."
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        var result = await confirmationService.ConfirmAsync(
            request,
            cancellationToken);

        return result.Status switch
        {
            PasswordResetConfirmationStatus.Success =>
                Ok(new
                {
                    message = "Password reset successfully.",
                    requiresReauthentication = true
                }),

            PasswordResetConfirmationStatus.InvalidVerification =>
                BadRequest(new
                {
                    message = "The verification is invalid or expired."
                }),

            PasswordResetConfirmationStatus.InvalidPassword =>
                BadRequest(new
                {
                    message =
                        "The new password does not meet the password requirements."
                }),

            PasswordResetConfirmationStatus.PasswordUnchanged =>
                BadRequest(new
                {
                    message =
                        "The new password must differ from the current password."
                }),

            PasswordResetConfirmationStatus.ConcurrentModification =>
                Conflict(new
                {
                    message =
                        "The account was modified. Please try again."
                }),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "Unable to reset the password."
                })
        };
    }
}
