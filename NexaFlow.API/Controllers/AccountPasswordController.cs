using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Extensions;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountPasswordController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AccountPasswordService passwordService) : ControllerBase
{
    [HttpPost("change-password")]
    [EnableRateLimiting(
        AccountRateLimitingExtensions.PasswordChangePolicy)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordDto request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await passwordService.ChangePasswordAsync(
            user,
            request,
            cancellationToken);

        if (!result.Succeeded)
        {

            if (result.Errors.Any(error =>
                error.Code == "InactiveAccount"))
            {
                return Unauthorized();
            }

            if (result.Errors.Any(error =>
                error.Code == "ConcurrencyFailure"))
            {
                return Conflict(new
                {
                    message =
                        "The account was modified. Please try again."
                });
            }

            if (result.Errors.Any(error =>
                error.Code == "PasswordMismatch"))
            {
                return BadRequest(new
                {
                    message = "The current password is incorrect."
                });
            }

            if (result.Errors.Any(error =>
                error.Code == "PasswordUnchanged"))
            {
                return BadRequest(new
                {
                    message =
                        "The new password must differ from the current password."
                });
            }

            if (result.Errors.Any(error =>
                error.Code.StartsWith(
                    "Password",
                    StringComparison.Ordinal)))
            {
                return BadRequest(new
                {
                    message =
                        "The new password does not meet the password requirements."
                });
            }

            return StatusCode(500, new
            {
                message = "Unable to change the password."
            });
        }

        await signInManager.SignOutAsync();

        return NoContent();
    }
}