using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/profile/photo")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AccountProfilePhotoController(
    UserManager<ApplicationUser> userManager,
    AccountProfilePhotoService photoService,
    AccountProfileService profileService) : ControllerBase
{
    private const long MaximumRequestBytes =
        11L * 1024 * 1024;

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaximumRequestBytes)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = MaximumRequestBytes)]
    public async Task<IActionResult> Upload(
        [FromForm(Name = "photo")] IFormFile? photo,
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
            return Unauthorized();

        if (photo is null || photo.Length == 0)
        {
            return BadRequest(new
            {
                message = "Choose an image to upload."
            });
        }

        try
        {
            var result = await photoService.UploadAsync(
                user,
                photo,
                cancellationToken);

            if (!result.Succeeded)
                return HandleIdentityFailure(result);

            return Ok(profileService.GetProfile(user));
        }
        catch (InvalidProfilePhotoException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
            return Unauthorized();

        var stream = await photoService.OpenReadAsync(
            user,
            cancellationToken);

        if (stream is null)
            return NotFound();

        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(stream, "image/jpeg");
    }

    [HttpDelete]
    public async Task<IActionResult> Remove()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
            return Unauthorized();

        var result = await photoService.RemoveAsync(user);

        if (!result.Succeeded)
            return HandleIdentityFailure(result);

        return Ok(profileService.GetProfile(user));
    }

    private IActionResult HandleIdentityFailure(
        IdentityResult result)
    {
        if (result.Errors.Any(error =>
            error.Code == "ConcurrencyFailure"))
        {
            return Conflict(new
            {
                message = "The account was modified. Please try again."
            });
        }

        return StatusCode(500, new
        {
            message = "Unable to update the profile photo."
        });
    }
}
