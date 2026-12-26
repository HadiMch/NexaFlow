using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.SecurityActivity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account/security-activity")]
public sealed class AccountSecurityActivityController(
    UserManager<ApplicationUser> userManager,
    AccountSecurityEventReadService eventRead)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AccountSecurityEventPageDto>> List(
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize =
            AccountSecurityEventReadService.DefaultPageSize,
        [FromQuery] DateTimeOffset? fromUtc = null,
        [FromQuery] DateTimeOffset? toUtc = null)
    {
        Response.Headers.CacheControl = "no-store";

        var userId = userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (page < 1 ||
            page > AccountSecurityEventReadService.MaximumPage ||
            pageSize < 1 ||
            pageSize > AccountSecurityEventReadService.MaximumPageSize)
        {
            return BadRequest(new
            {
                message = "Invalid pagination parameters."
            });
        }

        if (fromUtc.HasValue != toUtc.HasValue ||
            (fromUtc.HasValue && toUtc.HasValue &&
             (toUtc.Value <= fromUtc.Value ||
              toUtc.Value - fromUtc.Value > TimeSpan.FromHours(26))))
        {
            return BadRequest(new
            {
                message = "Invalid security activity date range."
            });
        }

        return Ok(await eventRead.ListAsync(
            userId,
            page,
            pageSize,
            ct, fromUtc, toUtc));
    }
}
