using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/email-change")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountEmailChangeController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    EmailChangeRequestService requestService,
    EmailChangeConfirmationService confirmationService)
    : ControllerBase
{
    [HttpPost("request")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.EmailChangeRequestPolicy)]
    public async Task<IActionResult> RequestEmailChange(
        [FromBody] RequestEmailChangeDto request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await requestService.RequestAsync(
            user,
            request,
            cancellationToken);

        return result.Status switch
        {
            EmailChangeRequestStatus.Success =>
                Accepted(new
                {
                    message = "Verification email sent.",
                    expiresAt = result.ExpiresAt
                }),

            EmailChangeRequestStatus.InactiveAccount =>
                Unauthorized(),

            EmailChangeRequestStatus.InvalidEmail =>
                BadRequest(new
                {
                    message = "A valid email address is required."
                }),

            EmailChangeRequestStatus.AccountLocked =>
                StatusCode(429, new
                {
                    message = "Too many attempts. Please try again later."
                }),

            EmailChangeRequestStatus.PasswordVerificationFailed =>
                BadRequest(new
                {
                    message = "Current password verification failed."
                }),

            EmailChangeRequestStatus.EmailUnchanged =>
                BadRequest(new
                {
                    message = "The new email must differ from the current email."
                }),

            EmailChangeRequestStatus.EmailUnavailable =>
                Conflict(new
                {
                    message = "The requested email address is unavailable."
                }),

            EmailChangeRequestStatus.ConcurrentModification =>
                Conflict(new
                {
                    message = "The account was modified. Please try again."
                }),

            EmailChangeRequestStatus.DeliveryFailed =>
                StatusCode(503, new
                {
                    message = "Unable to send the verification email."
                }),

            _ => StatusCode(500, new
            {
                message = "Unable to request an email change."
            })
        };
    }

    [HttpPost("confirm")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.EmailChangeConfirmationPolicy)]
    public async Task<IActionResult> ConfirmEmailChange(
        [FromBody] ConfirmEmailChangeDto request,
        CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var result = await confirmationService.ConfirmAsync(
            userId,
            request,
            cancellationToken);

        if (result.Succeeded)
        {
            await signInManager.SignOutAsync();
        }

        return result.Status switch
        {
            EmailChangeConfirmationStatus.Success =>
                Ok(new
                {
                    message = "Email address changed successfully.",
                    requiresReauthentication = true
                }),

            EmailChangeConfirmationStatus.InactiveAccount =>
                Unauthorized(),

            EmailChangeConfirmationStatus.InvalidVerification =>
                BadRequest(new
                {
                    message = "The verification is invalid or expired."
                }),

            EmailChangeConfirmationStatus.EmailUnavailable =>
                Conflict(new
                {
                    message = "The requested email address is unavailable."
                }),

            EmailChangeConfirmationStatus.ConcurrentModification =>
                Conflict(new
                {
                    message = "The account was modified. Please try again."
                }),

            _ => StatusCode(500, new
            {
                message = "Unable to confirm the email change."
            })
        };
    }
}
