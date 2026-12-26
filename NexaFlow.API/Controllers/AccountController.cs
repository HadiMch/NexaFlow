using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountController(
    UserManager<ApplicationUser> userManager,
    AccountProfileService profileService) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<AccountProfileDto>> GetProfile()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        return Ok(profileService.GetProfile(user));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<AccountProfileDto>> UpdateProfile(
        [FromBody] UpdateAccountProfileDto request)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await profileService.UpdateProfileAsync(
            user,
            request);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error =>
                error.Code == "ConcurrencyFailure"))
            {
                return Conflict(new
                {
                    message = "The account was modified. Please try again."
                });
            }

            if (result.Errors.Any(error =>
                error.Code == "InvalidProfileName"))
            {
                return BadRequest(new
                {
                    message = "Valid display, first and last names are required."
                });
            }

            return StatusCode(500, new
            {
                message = "Unable to update the account profile."
            });
        }

        return Ok(profileService.GetProfile(user));
    }
}